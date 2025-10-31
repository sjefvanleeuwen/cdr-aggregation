using Aggregation.Lib;

namespace CdrAggregator;

/// <summary>
/// Represents aggregated CDR data by EVSE
/// </summary>
public class EvseAggregation
{
    public string EvseId { get; set; } = string.Empty;
    public string LocationId { get; set; } = string.Empty;
    public int SessionCount { get; set; }
    public double TotalEnergyKwh { get; set; }
    public double TotalRevenue { get; set; }
    public int TotalConnectedSeconds { get; set; }
    public double AverageSessionDurationMinutes { get; set; }
    public double AverageEnergyPerSession { get; set; }
}

/// <summary>
/// Service for aggregating CDR data
/// </summary>
public class CdrAggregationService
{
    private readonly List<ChargeDetailRecord> _cdrs;

    public CdrAggregationService(List<ChargeDetailRecord> cdrs)
    {
        _cdrs = cdrs;
    }

    /// <summary>
    /// Aggregate CDRs by EVSE ID
    /// </summary>
    public List<EvseAggregation> AggregateByEvse()
    {
        // Group CDRs by EVSE ID
        var groupedByEvse = _cdrs.GroupBy(cdr => cdr.EvseIdRef);

        var aggregations = new List<EvseAggregation>();

        foreach (var group in groupedByEvse)
        {
            var evseIdRef = group.Key;
            var evseId = LookupTables.GetEvseId(evseIdRef);
            var cdrList = group.ToList();

            // Get location from first CDR in group (all should have same location for same EVSE)
            var locationIdRef = cdrList.First().LocationIdRef;
            var locationId = LookupTables.GetLocationId(locationIdRef);

            // Create an aggregator for numeric properties
            var config = new AggregationConfiguration<ChargeDetailRecord>()
                .Property(c => c.TotalEnergyKwh, AggregationMethod.Sum)
                .Property(c => c.TotalReimbursementAmountExclVat, AggregationMethod.Sum)
                .Property(c => c.TotalConnectedSeconds, AggregationMethod.Sum)
                .Exclude(c => c.TotalIdleSeconds)
                .Exclude(c => c.TotalRoamingAmountExclVat);

            var aggregator = new Aggregator<ChargeDetailRecord>(config);
            aggregator.AddRange(cdrList);

            var result = aggregator.GetAggregatedResult();

            var aggregation = new EvseAggregation
            {
                EvseId = evseId,
                LocationId = locationId,
                SessionCount = cdrList.Count,
                TotalEnergyKwh = (double)result.TotalEnergyKwh,
                TotalRevenue = (double)result.TotalReimbursementAmountExclVat,
                TotalConnectedSeconds = result.TotalConnectedSeconds,
                AverageSessionDurationMinutes = cdrList.Average(c => c.TotalConnectedSeconds) / 60.0,
                AverageEnergyPerSession = (double)cdrList.Average(c => c.TotalEnergyKwh)
            };

            aggregations.Add(aggregation);
        }

        return aggregations.OrderByDescending(a => a.TotalEnergyKwh).ToList();
    }

    /// <summary>
    /// Aggregate CDRs by Location ID
    /// </summary>
    public List<LocationAggregation> AggregateByLocation()
    {
        var groupedByLocation = _cdrs.GroupBy(cdr => cdr.LocationIdRef);

        var aggregations = new List<LocationAggregation>();

        foreach (var group in groupedByLocation)
        {
            var locationIdRef = group.Key;
            var locationId = LookupTables.GetLocationId(locationIdRef);
            var cdrList = group.ToList();

            var config = new AggregationConfiguration<ChargeDetailRecord>()
                .Property(c => c.TotalEnergyKwh, AggregationMethod.Sum)
                .Property(c => c.TotalReimbursementAmountExclVat, AggregationMethod.Sum)
                .Property(c => c.TotalConnectedSeconds, AggregationMethod.Sum);

            var aggregator = new Aggregator<ChargeDetailRecord>(config);
            aggregator.AddRange(cdrList);

            var result = aggregator.GetAggregatedResult();

            var aggregation = new LocationAggregation
            {
                LocationId = locationId,
                SessionCount = cdrList.Count,
                UniqueEvseCount = cdrList.Select(c => c.EvseIdRef).Distinct().Count(),
                TotalEnergyKwh = (double)result.TotalEnergyKwh,
                TotalRevenue = (double)result.TotalReimbursementAmountExclVat,
                TotalConnectedSeconds = result.TotalConnectedSeconds,
                AverageSessionDurationMinutes = cdrList.Average(c => c.TotalConnectedSeconds) / 60.0,
                AverageEnergyPerSession = (double)cdrList.Average(c => c.TotalEnergyKwh)
            };

            aggregations.Add(aggregation);
        }

        return aggregations.OrderByDescending(a => a.TotalRevenue).ToList();
    }

    /// <summary>
    /// Aggregate CDRs by CPO (Charge Point Operator)
    /// </summary>
    public List<CpoAggregation> AggregateByCpo()
    {
        var groupedByCpo = _cdrs.GroupBy(cdr => cdr.CpoIdRef);

        var aggregations = new List<CpoAggregation>();

        foreach (var group in groupedByCpo)
        {
            var cpoIdRef = group.Key;
            var cpoId = LookupTables.GetCpoId(cpoIdRef);
            var cdrList = group.ToList();

            var config = new AggregationConfiguration<ChargeDetailRecord>()
                .Property(c => c.TotalEnergyKwh, AggregationMethod.Sum)
                .Property(c => c.TotalReimbursementAmountExclVat, AggregationMethod.Sum)
                .Property(c => c.TotalConnectedSeconds, AggregationMethod.Sum);

            var aggregator = new Aggregator<ChargeDetailRecord>(config);
            aggregator.AddRange(cdrList);

            var result = aggregator.GetAggregatedResult();

            var aggregation = new CpoAggregation
            {
                CpoId = cpoId,
                SessionCount = cdrList.Count,
                UniqueLocationCount = cdrList.Select(c => c.LocationIdRef).Distinct().Count(),
                UniqueEvseCount = cdrList.Select(c => c.EvseIdRef).Distinct().Count(),
                TotalEnergyKwh = (double)result.TotalEnergyKwh,
                TotalRevenue = (double)result.TotalReimbursementAmountExclVat,
                AverageSessionDurationMinutes = cdrList.Average(c => c.TotalConnectedSeconds) / 60.0
            };

            aggregations.Add(aggregation);
        }

        return aggregations.OrderByDescending(a => a.TotalRevenue).ToList();
    }
}

/// <summary>
/// Represents aggregated CDR data by Location
/// </summary>
public class LocationAggregation
{
    public string LocationId { get; set; } = string.Empty;
    public int SessionCount { get; set; }
    public int UniqueEvseCount { get; set; }
    public double TotalEnergyKwh { get; set; }
    public double TotalRevenue { get; set; }
    public int TotalConnectedSeconds { get; set; }
    public double AverageSessionDurationMinutes { get; set; }
    public double AverageEnergyPerSession { get; set; }
}

/// <summary>
/// Represents aggregated CDR data by CPO
/// </summary>
public class CpoAggregation
{
    public string CpoId { get; set; } = string.Empty;
    public int SessionCount { get; set; }
    public int UniqueLocationCount { get; set; }
    public int UniqueEvseCount { get; set; }
    public double TotalEnergyKwh { get; set; }
    public double TotalRevenue { get; set; }
    public double AverageSessionDurationMinutes { get; set; }
}
