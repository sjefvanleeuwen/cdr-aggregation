using SimSharp;
using System.Collections.Concurrent;
using Newtonsoft.Json;

namespace CdrAggregator;

public class CdrSimulation
{
    private readonly Simulation env;
    private readonly Random random;
    private readonly List<ChargeDetailRecord> generatedCdrs;
    private readonly ConcurrentQueue<ChargeDetailRecord> cdrQueue;
    private readonly DateTime simulationStartDate = new DateTime(2024, 1, 1);
    
    // Simulation parameters
    private const int TotalLocations = 65000;
    private const int CdrsPerMonth = 50000;
    private const int SimulationMonths = 12; // Full year 2024
    private const int SimulationDays = 365; // Full year
    private const double CdrsPerDay = (CdrsPerMonth * SimulationMonths) / SimulationDays;
    private const double CdrsPerHour = CdrsPerDay / 24.0;
    
    // Charging patterns - peak hours have more activity
    private readonly Dictionary<int, double> hourlyMultipliers = new()
    {
        {0, 0.2}, {1, 0.1}, {2, 0.1}, {3, 0.1}, {4, 0.1}, {5, 0.2},
        {6, 0.5}, {7, 1.2}, {8, 1.5}, {9, 1.3}, {10, 1.1}, {11, 1.0},
        {12, 1.0}, {13, 0.9}, {14, 0.8}, {15, 0.9}, {16, 1.2}, {17, 1.8},
        {18, 2.0}, {19, 1.7}, {20, 1.3}, {21, 1.0}, {22, 0.7}, {23, 0.4}
    };

    public CdrSimulation(int seed = 42)
    {
        env = new Simulation();
        random = new Random(seed);
        generatedCdrs = new List<ChargeDetailRecord>();
        cdrQueue = new ConcurrentQueue<ChargeDetailRecord>();
        
        InitializeLookupTables();
    }

    private void InitializeLookupTables()
    {
        // Pre-populate lookup tables with realistic data
        Console.WriteLine("Initializing lookup tables...");
        
        // Generate location IDs (65,000 locations)
        for (int i = 0; i < TotalLocations; i++)
        {
            LookupTables.GetOrAddLocationId($"LOC-{i:D6}");
        }

        // Generate EVSE IDs and UIDs
        for (int i = 0; i < TotalLocations * 2; i++) // Assume 2 EVSEs per location on average
        {
            LookupTables.GetOrAddEvseId($"NL*TDR*E{i:D7}*{random.Next(100, 999)}");
            LookupTables.GetOrAddEvseUid($"EVSE-{i:D6}");
            LookupTables.GetOrAddConnectorId($"CONN-{i:D6}");
        }

        // Generate other reference data
        var cpoIds = new[] { "DETDR", "NLTNM", "NLBEC", "NLEWS", "NLIOE", "NLALE", "NLPOD" };
        var mspIds = new[] { "NLTDR", "NLTNM", "NLBEC", "NLEWS", "NLIOE", "NLALE", "NLPOD" };
        var currencies = new[] { "EUR", "USD", "GBP" };
        var tariffCodes = new[] { "FREE-2023", "STANDARD-2023", "PREMIUM-2023", "FAST-2023", "ULTRA-2023" };

        foreach (var cpo in cpoIds)
            LookupTables.GetOrAddCpoId(cpo);
        
        foreach (var msp in mspIds)
            LookupTables.GetOrAddMspId(msp);
        
        foreach (var currency in currencies)
            LookupTables.GetOrAddCurrencyCode(currency);
        
        foreach (var tariff in tariffCodes)
            LookupTables.GetOrAddTariffCode(tariff);

        // Generate token auth IDs
        for (int i = 0; i < 100000; i++)
        {
            LookupTables.GetOrAddTokenAuthId($"NL-TDR-C{random.Next(10000000, 99999999)}-{random.Next(1, 99)}");
        }

        Console.WriteLine($"Initialized lookup tables:");
        Console.WriteLine($"  Locations: {LookupTables.LocationIds.Count}");
        Console.WriteLine($"  EVSEs: {LookupTables.EvseIds.Count}");
        Console.WriteLine($"  Connectors: {LookupTables.ConnectorIds.Count}");
        Console.WriteLine($"  Tokens: {LookupTables.TokenAuthIds.Count}");
    }

    public IEnumerable<Event> RunSimulation()
    {
        Console.WriteLine($"Starting CDR simulation...");
        Console.WriteLine($"Target: {CdrsPerMonth * SimulationMonths:N0} CDRs total ({CdrsPerMonth:N0} CDRs/month × {SimulationMonths} months) across {TotalLocations:N0} locations");
        
        // Start charging session generators for each hour
        for (int hour = 0; hour < 24; hour++)
        {
            env.Process(GenerateChargingSessions(hour));
        }

        // Run simulation for the full year
        yield return env.Timeout(TimeSpan.FromDays(SimulationDays));
        
        Console.WriteLine($"Simulation completed. Generated {generatedCdrs.Count:N0} CDRs");
    }

    public void RunFullSimulation()
    {
        Console.WriteLine($"Starting CDR simulation...");
        Console.WriteLine($"Target: {CdrsPerMonth * SimulationMonths:N0} CDRs total ({CdrsPerMonth:N0} CDRs/month × {SimulationMonths} months) across {TotalLocations:N0} locations");
        
        // Start charging session generators for each hour
        for (int hour = 0; hour < 24; hour++)
        {
            env.Process(GenerateChargingSessions(hour));
        }

        // Run simulation for the full year
        env.Run(TimeSpan.FromDays(SimulationDays));
        
        Console.WriteLine($"Simulation completed. Generated {generatedCdrs.Count:N0} CDRs");
    }

    private IEnumerable<Event> GenerateChargingSessions(int hourOfDay)
    {
        while (true)
        {
            // Calculate sessions for this hour based on daily pattern
            double multiplier = hourlyMultipliers[hourOfDay];
            double sessionsThisHour = CdrsPerHour * multiplier;
            int actualSessions = (int)Math.Round(sessionsThisHour + (random.NextDouble() - 0.5) * sessionsThisHour * 0.3);

            for (int i = 0; i < actualSessions; i++)
            {
                // Random delay within the hour
                var delay = TimeSpan.FromMinutes(random.NextDouble() * 60);
                yield return env.Timeout(delay);

                // Generate a charging session
                var cdr = GenerateRealisticCdr();
                generatedCdrs.Add(cdr);
                cdrQueue.Enqueue(cdr);

                if (generatedCdrs.Count % 10000 == 0)
                {
                    Console.WriteLine($"Generated {generatedCdrs.Count:N0} CDRs at simulation time {env.Now}");
                }
            }

            // Wait for the next hour
            yield return env.Timeout(TimeSpan.FromHours(1) - TimeSpan.FromMinutes(random.NextDouble() * 60));
        }
    }

    private ChargeDetailRecord GenerateRealisticCdr()
    {
        // SimSharp's env.Now is a DateTime, not TimeSpan!
        // Just add random variation for this hour
        var baseDatetime = env.Now;
        var randomOffset = TimeSpan.FromSeconds(random.Next(0, 3600)); // Random within hour
        var startTime = baseDatetime.Add(randomOffset);
        
        // Adjust to 2024 range
        var year2024Start = new DateTime(2024, 1, 1);
        startTime = year2024Start.AddDays(random.Next(0, 365)).Add(startTime.TimeOfDay);
        
        // Realistic charging duration (15 minutes to 8 hours)
        var chargingDurationMinutes = GenerateChargingDuration();
        var endTime = startTime.AddMinutes(chargingDurationMinutes);

        // Energy consumption based on charging time and power
        var powerKw = GenerateChargingPower();
        var energyKwh = (decimal)(powerKw * (chargingDurationMinutes / 60.0));

        // Connected time includes some idle time
        var connectedSeconds = (int)(chargingDurationMinutes * 60);
        var idleSeconds = random.Next(0, Math.Min(300, connectedSeconds / 4)); // Up to 5 min idle or 25% of session

        var cdr = new ChargeDetailRecord
        {
            CdrId = Guid.NewGuid().ToString(),
            StartDateTime = startTime,
            EndDateTime = endTime,
            LocationIdRef = random.Next(0, LookupTables.LocationIds.Count),
            EvseIdRef = random.Next(0, LookupTables.EvseIds.Count),
            EvseUidRef = random.Next(0, LookupTables.EvseUids.Count),
            ConnectorIdRef = random.Next(0, LookupTables.ConnectorIds.Count),
            CpoIdRef = random.Next(0, LookupTables.CpoIds.Count),
            MspIdRef = random.Next(0, LookupTables.MspIds.Count),
            CurrencyCodeRef = 0, // EUR is most common
            TariffCodeRef = GenerateTariffCode(),
            TokenAuthIdRef = random.Next(0, LookupTables.TokenAuthIds.Count),
            TotalConnectedSeconds = connectedSeconds,
            TotalIdleSeconds = idleSeconds,
            TotalEnergyKwh = Math.Round(energyKwh, 5),
            TotalReimbursementAmountExclVat = CalculateReimbursement(energyKwh),
            TotalRoamingAmountExclVat = CalculateRoaming(energyKwh),
            ChargePeriods = GenerateChargePeriods(startTime, endTime, energyKwh)
        };

        return cdr;
    }

    private int GenerateChargingDuration()
    {
        // Realistic distribution of charging durations
        var rand = random.NextDouble();
        return rand switch
        {
            < 0.1 => random.Next(5, 15),      // Quick top-up
            < 0.3 => random.Next(15, 45),     // Short charge
            < 0.6 => random.Next(45, 120),    // Normal charge
            < 0.85 => random.Next(120, 300),  // Long charge
            _ => random.Next(300, 480)         // Full charge/overnight
        };
    }

    private double GenerateChargingPower()
    {
        // Different charging power levels
        var rand = random.NextDouble();
        return rand switch
        {
            < 0.2 => random.NextDouble() * 7 + 3,      // AC slow (3-10 kW)
            < 0.5 => random.NextDouble() * 12 + 11,    // AC fast (11-23 kW)
            < 0.8 => random.NextDouble() * 30 + 25,    // DC normal (25-55 kW)
            < 0.95 => random.NextDouble() * 95 + 55,   // DC fast (55-150 kW)
            _ => random.NextDouble() * 200 + 150        // DC ultra-fast (150-350 kW)
        };
    }

    private int GenerateTariffCode()
    {
        var rand = random.NextDouble();
        return rand switch
        {
            < 0.1 => 0,  // FREE-2023
            < 0.4 => 1,  // STANDARD-2023
            < 0.7 => 2,  // PREMIUM-2023
            < 0.9 => 3,  // FAST-2023
            _ => 4       // ULTRA-2023
        };
    }

    private decimal CalculateReimbursement(decimal energyKwh)
    {
        var baseRate = (decimal)random.NextDouble() * 0.3m + 0.25m; // €0.25-€0.55 per kWh
        return Math.Round(energyKwh * baseRate, 3);
    }

    private decimal CalculateRoaming(decimal energyKwh)
    {
        var roamingRate = (decimal)random.NextDouble() * 0.05m + 0.02m; // €0.02-€0.07 per kWh roaming fee
        return Math.Round(energyKwh * roamingRate, 3);
    }

    private List<ChargePeriod> GenerateChargePeriods(DateTime start, DateTime end, decimal totalEnergy)
    {
        var periods = new List<ChargePeriod>();
        
        // Most sessions have 1 period, some have multiple due to interruptions
        var periodCount = random.NextDouble() < 0.85 ? 1 : random.Next(2, 4);
        
        if (periodCount == 1)
        {
            periods.Add(new ChargePeriod
            {
                Start = start,
                End = end,
                Volumes = new List<Volume>
                {
                    new Volume { Dimension = "energy", VolumeValue = totalEnergy }
                }
            });
        }
        else
        {
            // Split into multiple periods
            var totalMinutes = (end - start).TotalMinutes;
            var currentTime = start;
            var remainingEnergy = totalEnergy;

            for (int i = 0; i < periodCount; i++)
            {
                var periodMinutes = i == periodCount - 1 
                    ? (end - currentTime).TotalMinutes 
                    : totalMinutes / periodCount * (0.8 + random.NextDouble() * 0.4);
                
                var periodEnd = currentTime.AddMinutes(periodMinutes);
                var periodEnergy = i == periodCount - 1 
                    ? remainingEnergy 
                    : remainingEnergy / (periodCount - i) * (0.8m + (decimal)random.NextDouble() * 0.4m);

                periods.Add(new ChargePeriod
                {
                    Start = currentTime,
                    End = periodEnd,
                    Volumes = new List<Volume>
                    {
                        new Volume { Dimension = "energy", VolumeValue = Math.Round(periodEnergy, 5) }
                    }
                });

                remainingEnergy -= periodEnergy;
                currentTime = periodEnd.AddMinutes(random.Next(1, 10)); // Small gap between periods
            }
        }

        return periods;
    }

    public List<ChargeDetailRecord> GetGeneratedCdrs() => new(generatedCdrs);
    
    public void SaveCdrsToJson(string filePath)
    {
        var jsonData = generatedCdrs.Take(100).Select(cdr => new
        {
            cdr_id = cdr.CdrId,
            charge_periods = cdr.ChargePeriods.Select(cp => new
            {
                start = cp.Start.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"),
                end = cp.End.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"),
                volumes = cp.Volumes.Select(v => new
                {
                    dimension = v.Dimension,
                    volume = v.VolumeValue.ToString()
                }).ToArray()
            }).ToArray(),
            connector_id = LookupTables.GetConnectorId(cdr.ConnectorIdRef),
            cpo_id = LookupTables.GetCpoId(cdr.CpoIdRef),
            currency_code = LookupTables.GetCurrencyCode(cdr.CurrencyCodeRef),
            end_datetime = cdr.EndDateTime.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"),
            evse_id = LookupTables.GetEvseId(cdr.EvseIdRef),
            evse_uid = LookupTables.GetEvseUid(cdr.EvseUidRef),
            location_id = LookupTables.GetLocationId(cdr.LocationIdRef),
            msp_id = LookupTables.GetMspId(cdr.MspIdRef),
            start_datetime = cdr.StartDateTime.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"),
            tariff_code = LookupTables.GetTariffCode(cdr.TariffCodeRef),
            token_auth_id = LookupTables.GetTokenAuthId(cdr.TokenAuthIdRef),
            total_connected_seconds = cdr.TotalConnectedSeconds,
            total_energy_kwh = cdr.TotalEnergyKwh.ToString(),
            total_idle_seconds = cdr.TotalIdleSeconds,
            total_reimbursement_amount_excl_vat = cdr.TotalReimbursementAmountExclVat.ToString(),
            total_roaming_amount_excl_vat = cdr.TotalRoamingAmountExclVat.ToString()
        });

        var json = JsonConvert.SerializeObject(jsonData, Formatting.Indented);
        File.WriteAllText(filePath, json);
        Console.WriteLine($"Saved sample of {jsonData.Count()} CDRs to {filePath}");
    }
}