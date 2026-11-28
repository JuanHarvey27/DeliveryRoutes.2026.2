// Backend/DistanceTable.cs
namespace Backend;

/// <summary>
/// Shortest distances and paths between the points that matter (the start location and the
/// pickup and delivery locations). Dijkstra runs once from each point, so later the route
/// planner only reads this table and never needs the graph again.
/// The graph is directed: Distance(x, y) and Distance(y, x) can be different.
/// </summary>
public sealed class DistanceTable
{
    private readonly Dictionary<string, ShortestPaths> _pathsFrom = new(); // Point -> Dijkstra result from that point.

    public DistanceTable(Graph<string> graph, IEnumerable<string> points)
    {
        foreach (string point in points)
        {
            if (!_pathsFrom.ContainsKey(point)) // A location can appear in several tasks: run Dijkstra once.
            {
                _pathsFrom[point] = ShortestPaths.Compute(graph, point);
            }
        }
    }

    /// <summary>The points Dijkstra was run from.</summary>
    public IReadOnlyCollection<string> Points => _pathsFrom.Keys;

    public double Distance(string from, string to) => From(from).DistanceTo(to);

    public List<string> PathBetween(string from, string to) => From(from).PathTo(to);

    /// <summary>
    /// Builds the table for a delivery day and checks that a route is possible: every task location
    /// must be reachable from the start and from every other task location. Throws ReachabilityException if not.
    /// </summary>
    public static DistanceTable ForDeliveries(Graph<string> city, string start, IReadOnlyList<Package> packages)
    {
        var taskLocations = packages.SelectMany(p => new[] { p.Pickup, p.Delivery }).Distinct().ToList();
        var table = new DistanceTable(city, taskLocations.Prepend(start));

        var errors = new List<string>();
        foreach (string from in table.Points)
        {
            var unreachable = taskLocations.Where(to => to != from && !table.From(from).CanReach(to)).ToList();
            if (unreachable.Count == 0) continue;

            string origin = from == start ? $"the start location '{start}'" : $"'{from}'";
            errors.Add($"From {origin} you cannot reach: {string.Join(", ", unreachable)}.");
        }

        if (errors.Count > 0) throw new ReachabilityException(errors);
        return table;
    }

    private ShortestPaths From(string point)
    {
        if (!_pathsFrom.TryGetValue(point, out var paths))
        {
            throw new KeyNotFoundException($"'{point}' is not one of the points of the distance table.");
        }
        return paths;
    }
}
