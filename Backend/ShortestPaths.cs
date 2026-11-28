// Backend/ShortestPaths.cs
namespace Backend;

/// <summary>
/// Result of running Dijkstra from one source vertex: the minimum distance to every reachable
/// vertex and the predecessor of each one, so the shortest path can be rebuilt.
/// Dijkstra (and not BFS) because the streets have different lengths: the path with fewer
/// streets is not always the shortest one.
/// </summary>
public sealed class ShortestPaths
{
    private readonly Dictionary<string, double> _distance;  // Vertex -> minimum distance from the source.
    private readonly Dictionary<string, string> _previous;  // Vertex -> vertex that comes right before it in the path.

    public string Source { get; }

    private ShortestPaths(string source, Dictionary<string, double> distance, Dictionary<string, string> previous)
    {
        Source = source;
        _distance = distance;
        _previous = previous;
    }

    /// <summary>Dijkstra with a PriorityQueue. O((V + E) log V).</summary>
    public static ShortestPaths Compute(Graph<string> graph, string source)
    {
        if (!graph.ContainsVertex(source))
        {
            throw new KeyNotFoundException($"Vertex '{source}' is not in the graph.");
        }

        var distance = new Dictionary<string, double> { [source] = 0 };
        var previous = new Dictionary<string, string>();
        var queue = new PriorityQueue<string, double>(); // Always gives back the vertex with the smallest distance.
        queue.Enqueue(source, 0);

        while (queue.TryDequeue(out string? vertex, out double vertexDistance))
        {
            // The queue can hold old entries of a vertex whose distance improved later: skip them.
            if (vertexDistance > distance[vertex]) continue;

            foreach (var edge in graph.EdgesFrom(vertex))
            {
                double newDistance = vertexDistance + edge.Weight;
                if (newDistance < distance.GetValueOrDefault(edge.To, double.PositiveInfinity))
                {
                    distance[edge.To] = newDistance; // Found a shorter way to edge.To: going through vertex.
                    previous[edge.To] = vertex;
                    queue.Enqueue(edge.To, newDistance);
                }
            }
        }

        return new ShortestPaths(source, distance, previous);
    }

    public bool CanReach(string target) => _distance.ContainsKey(target);

    /// <summary>Minimum distance from the source, or infinity if the target cannot be reached.</summary>
    public double DistanceTo(string target) => _distance.GetValueOrDefault(target, double.PositiveInfinity);

    /// <summary>The locations from the source to the target, both included, following the predecessors backwards.</summary>
    public List<string> PathTo(string target)
    {
        if (!CanReach(target))
        {
            throw new InvalidOperationException($"'{target}' cannot be reached from '{Source}'.");
        }

        var path = new List<string>();
        for (string? vertex = target; vertex != null; vertex = _previous.GetValueOrDefault(vertex))
        {
            path.Add(vertex); // The source has no predecessor, so the loop stops after adding it.
        }
        path.Reverse(); // It was built from the target to the source.
        return path;
    }
}
