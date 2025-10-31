using HotChocolate.Types;
using HotChocolate.Data;

namespace CdrAggregator;

/// <summary>
/// GraphQL Query type for querying CDR data
/// </summary>
public class CdrQuery
{
    private readonly List<ChargeDetailRecord> cdrs;
    private readonly CdrAggregationService aggregationService;

    public CdrQuery(List<ChargeDetailRecord> cdrData, CdrAggregationService aggregationService)
    {
        cdrs = cdrData;
        this.aggregationService = aggregationService;
    }

    [GraphQLName("getCdrs")]
    [UsePaging(DefaultPageSize = 50)]
    [UseFiltering]
    public IQueryable<CdrDto> GetCdrs(){
        return cdrs.Select(c => new CdrDto(c)).AsQueryable();
    }

    [GraphQLName("aggregateByEvse")]
    [UsePaging(DefaultPageSize = 50)]
    [UseFiltering]
    public IQueryable<EvseAggregation> AggregateByEvse()
    {
        return aggregationService.AggregateByEvse().AsQueryable();
    }

    [GraphQLName("aggregateByLocation")]
    [UsePaging(DefaultPageSize = 50)]
    [UseFiltering]
    public IQueryable<LocationAggregation> AggregateByLocation()
    {
        return aggregationService.AggregateByLocation().AsQueryable();
    }

    [GraphQLName("aggregateByCpo")]
    [UsePaging(DefaultPageSize = 50)]
    [UseFiltering]
    public IQueryable<CpoAggregation> AggregateByCpo()
    {
        return aggregationService.AggregateByCpo().AsQueryable();
    }
}

public class CdrDto
{
    public string CdrId { get; set; } = string.Empty;
    public DateTime StartDateTime { get; set; }
    public DateTime EndDateTime { get; set; }
    public string LocationId { get; set; } = string.Empty;
    public string EvseId { get; set; } = string.Empty;
    public string ConnectorId { get; set; } = string.Empty;
    public string CpoId { get; set; } = string.Empty;
    public string MspId { get; set; } = string.Empty;
    public string TariffCode { get; set; } = string.Empty;
    public double TotalEnergyKwh { get; set; }
    public int TotalConnectedSeconds { get; set; }
    public double TotalReimbursement { get; set; }

    public CdrDto(ChargeDetailRecord cdr)
    {
        CdrId = cdr.CdrId;
        StartDateTime = cdr.StartDateTime;
        EndDateTime = cdr.EndDateTime;
        LocationId = LookupTables.GetLocationId(cdr.LocationIdRef);
        EvseId = LookupTables.GetEvseId(cdr.EvseIdRef);
        ConnectorId = LookupTables.GetConnectorId(cdr.ConnectorIdRef);
        CpoId = LookupTables.GetCpoId(cdr.CpoIdRef);
        MspId = LookupTables.GetMspId(cdr.MspIdRef);
        TariffCode = LookupTables.GetTariffCode(cdr.TariffCodeRef);
        TotalEnergyKwh = (double)cdr.TotalEnergyKwh;
        TotalConnectedSeconds = cdr.TotalConnectedSeconds;
        TotalReimbursement = (double)cdr.TotalReimbursementAmountExclVat;
    }
}

public class CdrStatisticsDto
{
    public int TotalCdrs { get; set; }
    public double TotalEnergyKwh { get; set; }
    public double TotalRevenue { get; set; }
    public double AverageSessionDurationMinutes { get; set; }
    public double AverageEnergyPerSession { get; set; }
    public double MinEnergyKwh { get; set; }
    public double MaxEnergyKwh { get; set; }
    public int UniqueLocations { get; set; }
    public int UniqueEvses { get; set; }
    public int UniqueCpos { get; set; }
}

public class LocationUsageDto
{
    public string LocationId { get; set; } = string.Empty;
    public int SessionCount { get; set; }
    public double TotalEnergyKwh { get; set; }
    public double TotalRevenue { get; set; }
}

public class EvseUsageDto
{
    public string EvseId { get; set; } = string.Empty;
    public string LocationId { get; set; } = string.Empty;
    public int SessionCount { get; set; }
    public double TotalEnergyKwh { get; set; }
    public double AverageSessionDurationMinutes { get; set; }
}

public class CpoAnalyticsDto
{
    public string CpoId { get; set; } = string.Empty;
    public int SessionCount { get; set; }
    public double TotalEnergyKwh { get; set; }
    public double TotalRevenue { get; set; }
    public int UniqueLocations { get; set; }
    public int UniqueEvses { get; set; }
}

public class HourlyTrendDto
{
    public int Hour { get; set; }
    public int SessionCount { get; set; }
    public double TotalEnergyKwh { get; set; }
    public double AverageEnergyPerSession { get; set; }
}
