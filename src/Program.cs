using CdrAggregator;

namespace CdrAggregator;

class Program
{
    static void Main(string[] args)
    {
        Console.WriteLine("=== CDR Aggregation Simulation ===");
        Console.WriteLine("Generating realistic charge detail records using SimSharp...\n");

        // Create and run the simulation
        var simulation = new CdrSimulation(seed: 42);

        // Run the full simulation
        simulation.RunFullSimulation();

        // Get results
        var cdrs = simulation.GetGeneratedCdrs();

        Console.WriteLine($"\n=== Simulation Results ===");
        Console.WriteLine($"Total CDRs generated: {cdrs.Count:N0}");
        Console.WriteLine($"Memory usage optimization:");
        Console.WriteLine($"  Location IDs: {LookupTables.LocationIds.Count:N0} unique values");
        Console.WriteLine($"  EVSE IDs: {LookupTables.EvseIds.Count:N0} unique values");
        Console.WriteLine($"  Connector IDs: {LookupTables.ConnectorIds.Count:N0} unique values");
        Console.WriteLine($"  Token Auth IDs: {LookupTables.TokenAuthIds.Count:N0} unique values");

        if (cdrs.Count > 0)
        {
            var totalEnergy = cdrs.Sum(cdr => cdr.TotalEnergyKwh);
            var totalRevenue = cdrs.Sum(cdr => cdr.TotalReimbursementAmountExclVat);
            var avgSessionDuration = cdrs.Average(cdr => cdr.TotalConnectedSeconds / 60.0);
            var avgEnergy = cdrs.Average(cdr => (double)cdr.TotalEnergyKwh);

            Console.WriteLine($"\n=== Statistics ===");
            Console.WriteLine($"Total energy delivered: {totalEnergy:N2} kWh");
            Console.WriteLine($"Total revenue: €{totalRevenue:N2}");
            Console.WriteLine($"Average session duration: {avgSessionDuration:N1} minutes");
            Console.WriteLine($"Average energy per session: {avgEnergy:N2} kWh");
            
            var locationUsage = cdrs.GroupBy(cdr => cdr.LocationIdRef)
                                   .ToDictionary(g => g.Key, g => g.Count());
            var busyLocations = locationUsage.OrderByDescending(kvp => kvp.Value).Take(5);
            
            Console.WriteLine($"\nTop 5 busiest locations:");
            foreach (var location in busyLocations)
            {
                var locationId = LookupTables.GetLocationId(location.Key);
                Console.WriteLine($"  {locationId}: {location.Value} sessions");
            }
        }

        // Start GraphQL server
        Console.WriteLine($"\n=== Starting Hot Chocolate GraphQL Server ===");
        var graphqlServer = new GraphQLServerHost(cdrs, port: 5000);
        
        var cts = new CancellationTokenSource();
        var serverTask = graphqlServer.StartAsync(cts.Token);

        Console.WriteLine("Press 'q' to stop the server and exit...");
        while (true)
        {
            var key = Console.ReadKey(true);
            if (key.KeyChar == 'q' || key.KeyChar == 'Q')
            {
                break;
            }
        }

        cts.Cancel();
        graphqlServer.Stop();
        Console.WriteLine("Server stopped. Goodbye!");
    }
}