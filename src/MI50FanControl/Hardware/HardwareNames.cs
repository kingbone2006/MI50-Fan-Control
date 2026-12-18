using System.Management;
using MI50FanControl.Services;

namespace MI50FanControl.Hardware;

internal static class HardwareNames
{
    internal static string Clean(string? raw)
    {
        string name = raw?.Trim(' ', '\0', '\t', '\r', '\n') ?? "";
        return name.TrimEnd('.').ToUpperInvariant() switch
        {
            "UNKNOWN" or "DEFAULT STRING" or "NONE" or "N/A" or "NOT SPECIFIED" or
            "TO BE FILLED BY O.E.M" or "BASE BOARD PRODUCT NAME" or "SYSTEM PRODUCT NAME" => "",
            _ => name
        };
    }

    internal static string JoinNames(IEnumerable<string> names) => string.Join(", ", names
        .Select(Clean).Where(n => n.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase));

    internal static string Board(string? maker, string? model)
    {
        string brand = Clean(maker), product = Clean(model);
        if (product.Length == 0 || product.StartsWith(brand, StringComparison.OrdinalIgnoreCase)) return product;
        return $"{brand} {product}";
    }

    internal static string ReadBoard()
    {
        try
        {
            using var query = new ManagementObjectSearcher("SELECT Manufacturer, Product FROM Win32_BaseBoard");
            using var rows = query.Get();
            var boards = new List<string>();
            foreach (ManagementBaseObject row in rows)
                using (row) boards.Add(Board(row["Manufacturer"] as string, row["Product"] as string));
            return JoinNames(boards);
        }
        catch (Exception ex) { LogService.Instance.Warn("Motherboard", ex.Message); return ""; }
    }

    // Never substitute another video controller for the adapter supplying telemetry.
    internal static string Adapter(string? reportedName, string? pnpId)
    {
        string name = Clean(reportedName);
        if (name.Length > 0 || string.IsNullOrWhiteSpace(pnpId)) return name;
        try
        {
            using var query = new ManagementObjectSearcher("SELECT Name, PNPDeviceID FROM Win32_VideoController");
            using var rows = query.Get();
            foreach (ManagementBaseObject row in rows)
                using (row)
                    if (string.Equals(pnpId.Trim(), row["PNPDeviceID"] as string, StringComparison.OrdinalIgnoreCase))
                        return Clean(row["Name"] as string);
        }
        catch (Exception ex) { LogService.Instance.Warn("GPU", ex.Message); }
        return "";
    }
}
