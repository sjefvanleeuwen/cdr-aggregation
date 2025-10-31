using SimSharp;
using Newtonsoft.Json;

namespace CdrAggregator;

// CDR structure based on TandemDrive format
public class ChargeDetailRecord
{
    public string CdrId { get; set; } = string.Empty;
    public List<ChargePeriod> ChargePeriods { get; set; } = new();
    public int ConnectorIdRef { get; set; }
    public int CpoIdRef { get; set; }
    public int CurrencyCodeRef { get; set; }
    public DateTime EndDateTime { get; set; }
    public int EvseIdRef { get; set; }
    public int EvseUidRef { get; set; }
    public int LocationIdRef { get; set; }
    public int MspIdRef { get; set; }
    public DateTime StartDateTime { get; set; }
    public int TariffCodeRef { get; set; }
    public int TokenAuthIdRef { get; set; }
    public int TotalConnectedSeconds { get; set; }
    public decimal TotalEnergyKwh { get; set; }
    public int TotalIdleSeconds { get; set; }
    public decimal TotalReimbursementAmountExclVat { get; set; }
    public decimal TotalRoamingAmountExclVat { get; set; }
}

public class ChargePeriod
{
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
    public List<Volume> Volumes { get; set; } = new();
}

public class Volume
{
    public string Dimension { get; set; } = string.Empty;
    public decimal VolumeValue { get; set; }
}

// Lookup tables to reduce memory footprint
public static class LookupTables
{
    public static readonly List<string> ConnectorIds = new();
    public static readonly List<string> CpoIds = new();
    public static readonly List<string> CurrencyCodes = new();
    public static readonly List<string> EvseIds = new();
    public static readonly List<string> EvseUids = new();
    public static readonly List<string> LocationIds = new();
    public static readonly List<string> MspIds = new();
    public static readonly List<string> TariffCodes = new();
    public static readonly List<string> TokenAuthIds = new();

    private static readonly Dictionary<string, int> ConnectorIdIndex = new();
    private static readonly Dictionary<string, int> CpoIdIndex = new();
    private static readonly Dictionary<string, int> CurrencyCodeIndex = new();
    private static readonly Dictionary<string, int> EvseIdIndex = new();
    private static readonly Dictionary<string, int> EvseUidIndex = new();
    private static readonly Dictionary<string, int> LocationIdIndex = new();
    private static readonly Dictionary<string, int> MspIdIndex = new();
    private static readonly Dictionary<string, int> TariffCodeIndex = new();
    private static readonly Dictionary<string, int> TokenAuthIdIndex = new();

    public static int GetOrAddConnectorId(string value) => GetOrAdd(value, ConnectorIds, ConnectorIdIndex);
    public static int GetOrAddCpoId(string value) => GetOrAdd(value, CpoIds, CpoIdIndex);
    public static int GetOrAddCurrencyCode(string value) => GetOrAdd(value, CurrencyCodes, CurrencyCodeIndex);
    public static int GetOrAddEvseId(string value) => GetOrAdd(value, EvseIds, EvseIdIndex);
    public static int GetOrAddEvseUid(string value) => GetOrAdd(value, EvseUids, EvseUidIndex);
    public static int GetOrAddLocationId(string value) => GetOrAdd(value, LocationIds, LocationIdIndex);
    public static int GetOrAddMspId(string value) => GetOrAdd(value, MspIds, MspIdIndex);
    public static int GetOrAddTariffCode(string value) => GetOrAdd(value, TariffCodes, TariffCodeIndex);
    public static int GetOrAddTokenAuthId(string value) => GetOrAdd(value, TokenAuthIds, TokenAuthIdIndex);

    private static int GetOrAdd(string value, List<string> list, Dictionary<string, int> index)
    {
        if (index.TryGetValue(value, out int existingIndex))
            return existingIndex;

        int newIndex = list.Count;
        list.Add(value);
        index[value] = newIndex;
        return newIndex;
    }

    public static string GetConnectorId(int index) => ConnectorIds[index];
    public static string GetCpoId(int index) => CpoIds[index];
    public static string GetCurrencyCode(int index) => CurrencyCodes[index];
    public static string GetEvseId(int index) => EvseIds[index];
    public static string GetEvseUid(int index) => EvseUids[index];
    public static string GetLocationId(int index) => LocationIds[index];
    public static string GetMspId(int index) => MspIds[index];
    public static string GetTariffCode(int index) => TariffCodes[index];
    public static string GetTokenAuthId(int index) => TokenAuthIds[index];
}