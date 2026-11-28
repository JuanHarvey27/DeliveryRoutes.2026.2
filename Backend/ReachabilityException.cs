// Backend/ReachabilityException.cs
namespace Backend;

/// <summary>
/// Thrown when some task locations cannot be reached respecting the street directions,
/// so no valid route exists. It carries every problem found.
/// </summary>
public class ReachabilityException : Exception
{
    public IReadOnlyList<string> Errors { get; }

    public ReachabilityException(IReadOnlyList<string> errors)
        : base(BuildMessage(errors))
    {
        Errors = errors;
    }

    private static string BuildMessage(IReadOnlyList<string> errors)
    {
        string header = "The route cannot be planned: some locations cannot be reached respecting the street directions:";
        return header + Environment.NewLine + string.Join(Environment.NewLine, errors.Select(e => $"  - {e}"));
    }
}
