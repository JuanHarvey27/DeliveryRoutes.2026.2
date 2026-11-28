// Backend/RoutePlanner.cs
namespace Backend;

/// <summary>
/// Decides in which order the courier visits the pickup and delivery locations.
/// It works on the distance table (Dijkstra from every point that matters), not on the graph.
/// </summary>
public class RoutePlanner
{
    private readonly DistanceTable _distances;

    public string Start { get; }
    public IReadOnlyList<Package> Packages { get; }

    /// <summary>Builds the distance table; throws ReachabilityException if no valid route exists.</summary>
    public RoutePlanner(Graph<string> city, IReadOnlyList<Package> packages, string start)
    {
        Start = start;
        Packages = packages;
        _distances = DistanceTable.ForDeliveries(city, start, packages);
    }

    /// <summary>The best route the planner finds.</summary>
    public List<Stop> Plan() => NearestNeighborRoute();

    /// <summary>
    /// Greedy heuristic: from the current location, always go to the closest valid stop, that is,
    /// the pickup of a package not picked up yet or the delivery of a package already carried.
    /// Always gives a valid route, but usually not a short one.
    /// </summary>
    public List<Stop> NearestNeighborRoute()
    {
        var route = new List<Stop>(Packages.Count * 2);
        var pickedUp = new HashSet<int>();
        var delivered = new HashSet<int>();
        string current = Start;

        while (delivered.Count < Packages.Count)
        {
            Stop best = default;
            double bestDistance = double.PositiveInfinity;

            foreach (var package in Packages)
            {
                if (delivered.Contains(package.Id)) continue; // Nothing left to do with this package.

                Stop candidate = pickedUp.Contains(package.Id)
                    ? new Stop(package.Delivery, StopKind.Delivery, package.Id)
                    : new Stop(package.Pickup, StopKind.Pickup, package.Id);

                double distance = _distances.Distance(current, candidate.Location);
                if (distance < bestDistance) // Strict '<': on a tie the lowest package id wins, so the result is reproducible.
                {
                    best = candidate;
                    bestDistance = distance;
                }
            }

            route.Add(best);
            if (best.Kind == StopKind.Pickup) pickedUp.Add(best.PackageId);
            else delivered.Add(best.PackageId);
            current = best.Location;
        }

        return route;
    }

    /// <summary>Total meters of the route: the sum of every leg, starting at the start location.</summary>
    public double TotalDistance(IReadOnlyList<Stop> route)
    {
        double total = 0;
        string current = Start;
        foreach (var stop in route)
        {
            total += _distances.Distance(current, stop.Location);
            current = stop.Location;
        }
        return total;
    }

    /// <summary>
    /// True if every package is picked up exactly once at its pickup location and delivered exactly
    /// once at its delivery location, after being picked up.
    /// </summary>
    public bool IsValid(IReadOnlyList<Stop> route)
    {
        if (route.Count != Packages.Count * 2) return false;

        var packagesById = Packages.ToDictionary(p => p.Id);
        var pickedUp = new HashSet<int>();
        var delivered = new HashSet<int>();

        foreach (var stop in route)
        {
            if (!packagesById.TryGetValue(stop.PackageId, out var package)) return false; // Unknown package.

            if (stop.Kind == StopKind.Pickup)
            {
                // HashSet.Add returns false if the package was already picked up.
                if (stop.Location != package.Pickup || !pickedUp.Add(package.Id)) return false;
            }
            else
            {
                if (stop.Location != package.Delivery || !pickedUp.Contains(package.Id) || !delivered.Add(package.Id)) return false;
            }
        }

        return delivered.Count == Packages.Count;
    }

    /// <summary>Shortest distance in meters from one point of the route to another.</summary>
    public double Distance(string from, string to) => _distances.Distance(from, to);

    /// <summary>The streets of the shortest path between two points of the route.</summary>
    public List<string> PathBetween(string from, string to) => _distances.PathBetween(from, to);
}
