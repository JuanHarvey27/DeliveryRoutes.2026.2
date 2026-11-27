// Backend/CityFile.cs
using System.Globalization;

namespace Backend;

/// <summary>
/// Loads and validates the city map. One street per line: from,to,distance_in_meters,direction.
/// A OneWay street becomes one edge (from -> to); a TwoWay street becomes two edges, one in each
/// direction with the same distance.
/// </summary>
public static class CityFile
{
    private const string TwoWay = "TwoWay";
    private const string OneWay = "OneWay";

    public static CityMap Load(string path)
    {
        var graph = new Graph<string>(directed: true);
        var errors = new List<string>();
        var streetLines = new Dictionary<(string, string), int>(); // Street (unordered pair) -> line where it was defined.
        int streetCount = 0, oneWayCount = 0;

        foreach (var (lineNumber, fields) in FlatFileReader.ReadRecords(path))
        {
            if (fields.Length != 4)
            {
                errors.Add($"Line {lineNumber}: expected 4 fields (from,to,distance_in_meters,direction) but found {fields.Length}.");
                continue;
            }

            string from = fields[0], to = fields[1], distanceText = fields[2], directionText = fields[3];
            int errorsBefore = errors.Count;

            if (from.Length == 0 || to.Length == 0)
            {
                errors.Add($"Line {lineNumber}: the street must have a start and an end location.");
            }
            else if (from == to)
            {
                errors.Add($"Line {lineNumber}: the street starts and ends at the same location '{from}'.");
            }

            if (!TryParseDistance(distanceText, out double distance))
            {
                errors.Add($"Line {lineNumber}: the distance '{distanceText}' is not a positive number.");
            }

            bool isOneWay = directionText.Equals(OneWay, StringComparison.OrdinalIgnoreCase);
            if (!isOneWay && !directionText.Equals(TwoWay, StringComparison.OrdinalIgnoreCase))
            {
                errors.Add($"Line {lineNumber}: the direction '{directionText}' is not {TwoWay} or {OneWay}.");
            }

            if (errors.Count > errorsBefore) continue; // This line is invalid: do not add it to the graph.

            // A,B and B,A are the same street, so the key does not depend on the order.
            var key = string.CompareOrdinal(from, to) < 0 ? (from, to) : (to, from);
            if (streetLines.TryGetValue(key, out int firstLine))
            {
                errors.Add($"Line {lineNumber}: the street between '{from}' and '{to}' was already defined on line {firstLine}.");
                continue;
            }
            streetLines[key] = lineNumber;

            graph.AddEdge(from, to, distance);
            if (!isOneWay) graph.AddEdge(to, from, distance);

            streetCount++;
            if (isOneWay) oneWayCount++;
        }

        if (streetCount == 0 && errors.Count == 0)
        {
            errors.Add("The file has no streets.");
        }

        if (errors.Count > 0) throw new DataFileException(path, errors);

        return new CityMap(graph, streetCount, oneWayCount);
    }

    private static bool TryParseDistance(string text, out double distance)
    {
        // Invariant culture: the decimal separator is always '.', whatever the computer's language is.
        return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out distance)
               && double.IsFinite(distance)
               && distance > 0;
    }
}
