// Backend/PackageFile.cs
using System.Globalization;

namespace Backend;

/// <summary>
/// Loads and validates the package tasks. One task per line: location,action,package.
/// The lines can come in any order; they are grouped by package id, and every package
/// must end up with exactly one pickup and exactly one delivery.
/// </summary>
public static class PackageFile
{
    /// <summary>Where a task was found: the location and the line of the file.</summary>
    private readonly record struct TaskLine(string Location, int LineNumber);

    public static List<Package> Load(string path, Graph<string> city)
    {
        var errors = new List<string>();
        var pickups = new Dictionary<int, TaskLine>();
        var deliveries = new Dictionary<int, TaskLine>();
        bool hasTasks = false;

        foreach (var (lineNumber, fields) in FlatFileReader.ReadRecords(path))
        {
            hasTasks = true;
            if (fields.Length != 3)
            {
                errors.Add($"Line {lineNumber}: expected 3 fields (location,action,package) but found {fields.Length}.");
                continue;
            }

            string location = fields[0], actionText = fields[1], packageText = fields[2];

            if (!city.ContainsVertex(location))
            {
                errors.Add($"Line {lineNumber}: the location '{location}' does not exist in the city map.");
            }

            bool validAction = TryParseAction(actionText, out StopKind action);
            if (!validAction)
            {
                errors.Add($"Line {lineNumber}: the action '{actionText}' is not {StopKind.Pickup} or {StopKind.Delivery}.");
            }

            bool validId = TryParsePackageId(packageText, out int packageId);
            if (!validId)
            {
                errors.Add($"Line {lineNumber}: the package number '{packageText}' is not an integer greater than 0.");
            }

            // Without a valid action and id we cannot tell which package this task belongs to.
            if (!validAction || !validId) continue;

            var tasks = action == StopKind.Pickup ? pickups : deliveries;
            if (tasks.TryGetValue(packageId, out TaskLine first))
            {
                string actionName = action == StopKind.Pickup ? "pickup" : "delivery";
                errors.Add($"Line {lineNumber}: package {packageId} already has a {actionName} on line {first.LineNumber}.");
                continue;
            }
            tasks[packageId] = new TaskLine(location, lineNumber);
        }

        if (!hasTasks)
        {
            errors.Add("The file has no tasks.");
        }

        // Every package needs both tasks: report the ones that only have one of them.
        var packageIds = pickups.Keys.Union(deliveries.Keys).Order().ToList();
        foreach (int id in packageIds)
        {
            if (!deliveries.ContainsKey(id))
            {
                errors.Add($"Package {id}: has a pickup (line {pickups[id].LineNumber}) but no delivery.");
            }
            else if (!pickups.ContainsKey(id))
            {
                errors.Add($"Package {id}: has a delivery (line {deliveries[id].LineNumber}) but no pickup.");
            }
        }

        if (errors.Count > 0) throw new DataFileException(path, errors);

        return packageIds.Select(id => new Package(id, pickups[id].Location, deliveries[id].Location)).ToList();
    }

    private static bool TryParseAction(string text, out StopKind action)
    {
        // Explicit comparison instead of Enum.TryParse, which would also accept numbers like "0" or "1".
        if (text.Equals(nameof(StopKind.Pickup), StringComparison.OrdinalIgnoreCase))
        {
            action = StopKind.Pickup;
            return true;
        }
        if (text.Equals(nameof(StopKind.Delivery), StringComparison.OrdinalIgnoreCase))
        {
            action = StopKind.Delivery;
            return true;
        }
        action = default;
        return false;
    }

    private static bool TryParsePackageId(string text, out int id)
    {
        // NumberStyles.None: only digits, so "+3", "-3" or "3.0" are rejected.
        return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out id) && id > 0;
    }
}
