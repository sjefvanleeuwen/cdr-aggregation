using HotChocolate.Execution.Configuration;
using HotChocolate.Types;
using HotChocolate.Data;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace CdrAggregator;

public class GraphQLServerHost
{
    private readonly List<ChargeDetailRecord> cdrData;
    private readonly int port;
    private WebApplication? app;

    public GraphQLServerHost(List<ChargeDetailRecord> cdrData, int port = 5000)
    {
        this.cdrData = cdrData;
        this.port = port;
    }

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        var builder = WebApplication.CreateBuilder(new[] { $"--urls=http://localhost:{port}" });

        // Add GraphQL services with dependency injection
        builder.Services
            .AddSingleton(cdrData)
            .AddSingleton<CdrAggregationService>()
            .AddSingleton<CdrQuery>()
            .AddGraphQLServer()
            .AddQueryType<CdrQuery>()
            .AddFiltering()
            .AddInMemorySubscriptions();

        app = builder.Build();

        // Configure GraphQL endpoint
        app.MapGraphQL("/graphql");

        // Add a simple HTML UI
        app.MapGet("/", () => GetGraphQLPlaygroundHtml());

        Console.WriteLine($"\n=== GraphQL Server Started ===");
        Console.WriteLine($"GraphQL Endpoint: http://localhost:{port}/graphql");
        Console.WriteLine($"Playground: http://localhost:{port}/");
        Console.WriteLine($"Press 'q' to stop the server...\n");

        // Start the server
        _ = app.RunAsync($"http://localhost:{port}");

        // Keep the server running
        while (!cancellationToken.IsCancellationRequested)
        {
            await Task.Delay(100, cancellationToken);
        }
    }

    public void Stop()
    {
        app?.StopAsync().Wait(TimeSpan.FromSeconds(5));
    }

    private string GetGraphQLPlaygroundHtml()
    {
        return @"<!DOCTYPE html>
<html>
<head>
    <title>CDR GraphQL API</title>
    <style>
        * { margin: 0; padding: 0; box-sizing: border-box; }
        body { font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; background: linear-gradient(135deg, #667eea 0%, #764ba2 100%); min-height: 100vh; padding: 20px; }
        .container { max-width: 1400px; margin: 0 auto; }
        .header { background: white; border-radius: 8px; padding: 30px; margin-bottom: 20px; box-shadow: 0 2px 8px rgba(0,0,0,0.1); }
        h1 { color: #333; margin-bottom: 10px; }
        .description { color: #666; margin-bottom: 20px; }
        .grid { display: grid; grid-template-columns: 1fr 1fr; gap: 20px; }
        .card { background: white; border-radius: 8px; padding: 20px; box-shadow: 0 2px 8px rgba(0,0,0,0.1); }
        .card h3 { color: #667eea; margin-bottom: 15px; }
        .query-box textarea { width: 100%; height: 200px; padding: 10px; border: 1px solid #ddd; border-radius: 4px; font-family: 'Courier New', monospace; font-size: 12px; }
        .button-group { margin-top: 15px; display: flex; gap: 10px; }
        button { background: #667eea; color: white; border: none; padding: 10px 20px; border-radius: 4px; cursor: pointer; font-size: 14px; transition: background 0.3s; }
        button:hover { background: #764ba2; }
        button.secondary { background: #ccc; color: #333; }
        button.secondary:hover { background: #aaa; }
        .result { background: #f5f5f5; padding: 15px; border-radius: 4px; max-height: 300px; overflow-y: auto; font-family: 'Courier New', monospace; font-size: 12px; white-space: pre-wrap; word-wrap: break-word; }
        .examples { margin-top: 20px; }
        .example-item { background: #f9f9f9; padding: 10px; margin: 10px 0; border-left: 3px solid #667eea; cursor: pointer; }
        .example-item:hover { background: #f0f0f0; }
        @media (max-width: 900px) { .grid { grid-template-columns: 1fr; } }
    </style>
</head>
<body>
    <div class=""container"">
        <div class=""header"">
            <h1>📊 CDR GraphQL API Explorer</h1>
            <p class=""description"">Query charge detail records from the CDR simulation dataset</p>
        </div>

        <div class=""grid"">
            <div class=""card"">
                <h3>Query Editor</h3>
                <div class=""query-box"">
                    <textarea id=""query"" placeholder=""Enter GraphQL query..."">{ cdrCount statistics { totalCdrs totalEnergyKwh totalRevenue } }</textarea>
                </div>
                <div class=""button-group"">
                    <button onclick=""executeQuery()"">▶ Execute</button>
                    <button class=""secondary"" onclick=""clearQuery()"">Clear</button>
                </div>
                <div id=""result"" class=""result"" style=""display:none; margin-top: 15px;""></div>
            </div>

            <div class=""card"">
                <h3>Example Queries</h3>
                <div class=""examples"">
                    <div class=""example-item"" onclick=""loadExample('{ cdrCount }')"">CDR Count</div>
                    <div class=""example-item"" onclick=""loadExample('{ statistics { totalCdrs totalEnergyKwh totalRevenue averageSessionDurationMinutes averageEnergyPerSession uniqueLocations uniqueEvses uniqueCpos } }')"">Statistics</div>
                    <div class=""example-item"" onclick=""loadExample('{ locationUsage(top: 10) { locationId sessionCount totalEnergyKwh totalRevenue } }')"">Top Locations</div>
                    <div class=""example-item"" onclick=""loadExample('{ cpoAnalytics { cpoId sessionCount totalEnergyKwh totalRevenue uniqueLocations } }')"">CPO Analytics</div>
                    <div class=""example-item"" onclick=""loadExample('{ hourlyTrends { hour sessionCount totalEnergyKwh averageEnergyPerSession } }')"">Hourly Trends</div>
                    <div class=""example-item"" onclick=""loadExample('{ evseUsage(top: 5) { evseId locationId sessionCount totalEnergyKwh } }')"">Top EVSEs</div>
                    <div class=""example-item"" onclick=""loadExample('{ cdrs(skip: 0, take: 5) { cdrId startDateTime locationId totalEnergyKwh } }')"">Sample CDRs</div>
                </div>
            </div>
        </div>
    </div>

    <script>
        function executeQuery() {
            const query = document.getElementById('query').value;
            const resultDiv = document.getElementById('result');
            
            fetch('/graphql', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ query })
            })
            .then(response => response.json())
            .then(data => {
                resultDiv.style.display = 'block';
                resultDiv.textContent = JSON.stringify(data, null, 2);
            })
            .catch(error => {
                resultDiv.style.display = 'block';
                resultDiv.textContent = 'Error: ' + error.message;
            });
        }
        
        function loadExample(query) {
            document.getElementById('query').value = query;
            executeQuery();
        }
        
        function clearQuery() {
            document.getElementById('query').value = '';
            document.getElementById('result').style.display = 'none';
        }
    </script>
</body>
</html>";
    }
}
