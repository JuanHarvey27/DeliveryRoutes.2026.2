// Backend/FlatFileReader.cs
namespace Backend;

/// <summary>A data line of a flat file: its 1-based line number and its fields, already trimmed.</summary>
public readonly record struct FlatFileRecord(int LineNumber, string[] Fields);

/// <summary>
/// Reads the comma separated flat files used in the course. Blank lines and lines that start
/// with '#' are comments and are skipped; every other line is split by commas and each field
/// is trimmed, so spaces around the commas are allowed.
/// </summary>
public static class FlatFileReader
{
    public static IEnumerable<FlatFileRecord> ReadRecords(string path)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"The file '{path}' does not exist.", path);
        }

        int lineNumber = 0;
        foreach (string rawLine in File.ReadLines(path))
        {
            lineNumber++;
            string line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith('#')) continue; // Blank line or comment.

            string[] fields = line.Split(',').Select(field => field.Trim()).ToArray();
            yield return new FlatFileRecord(lineNumber, fields);
        }
    }
}
