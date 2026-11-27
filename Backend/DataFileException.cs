// Backend/DataFileException.cs
namespace Backend;

/// <summary>
/// Thrown when an input file has invalid data. It carries every problem found in the file
/// (not only the first one), so the user can fix them all in a single pass.
/// </summary>
public class DataFileException : Exception
{
    public string FilePath { get; }
    public IReadOnlyList<string> Errors { get; }

    public DataFileException(string filePath, IReadOnlyList<string> errors)
        : base(BuildMessage(filePath, errors))
    {
        FilePath = filePath;
        Errors = errors;
    }

    private static string BuildMessage(string filePath, IReadOnlyList<string> errors)
    {
        string header = $"The file '{filePath}' has {errors.Count} error(s):";
        return header + Environment.NewLine + string.Join(Environment.NewLine, errors.Select(e => $"  - {e}"));
    }
}
