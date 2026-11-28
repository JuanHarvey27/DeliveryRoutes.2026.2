// Backend/RoutePlanner.cs
namespace Backend;

/// <summary>
/// Decides in which order the courier visits the pickup and delivery locations.
/// It works on the distance table (Dijkstra from every point that matters), not on the graph.
/// </summary>
public class RoutePlanner
{
    /// <summary>Number of random insertion orders tried, besides the greedy route and the id order.</summary>
    public const int Restarts = 200;

    /// <summary>Fixed seed, so every run gives exactly the same route.</summary>
    public const int Seed = 2026;

    private readonly DistanceTable _distances;

    // Fast version of the distance table for the improvement heuristics:
    // every point gets a number and the distances are stored in a matrix.
    private readonly double[,] _matrix;   // _matrix[a, b] = meters from point a to point b.
    private readonly int _startPoint;     // Number of the start location.
    private readonly int[] _taskPoint;    // Task -> number of its location. Task 2k = pickup of Packages[k], 2k + 1 = its delivery.

    public string Start { get; }
    public IReadOnlyList<Package> Packages { get; }

    /// <summary>Builds the distance table; throws ReachabilityException if no valid route exists.</summary>
    public RoutePlanner(Graph<string> city, IReadOnlyList<Package> packages, string start)
    {
        Start = start;
        Packages = packages;
        _distances = DistanceTable.ForDeliveries(city, start, packages);

        var points = _distances.Points.ToList();
        var pointNumber = new Dictionary<string, int>();
        for (int i = 0; i < points.Count; i++) pointNumber[points[i]] = i;

        _matrix = new double[points.Count, points.Count];
        for (int a = 0; a < points.Count; a++)
        {
            for (int b = 0; b < points.Count; b++)
            {
                _matrix[a, b] = _distances.Distance(points[a], points[b]);
            }
        }

        _startPoint = pointNumber[start];
        _taskPoint = new int[packages.Count * 2];
        for (int k = 0; k < packages.Count; k++)
        {
            _taskPoint[2 * k] = pointNumber[packages[k].Pickup];
            _taskPoint[2 * k + 1] = pointNumber[packages[k].Delivery];
        }
    }

    /// <summary>
    /// The best route the planner finds. It builds several starting routes (the greedy one,
    /// insertion in id order and insertion in random orders), improves each one with
    /// relocation and keeps the shortest.
    /// </summary>
    public List<Stop> Plan()
    {
        List<int> best = Relocate(ToTasks(NearestNeighborRoute()));
        double bestCost = Cost(best);

        var random = new Random(Seed);
        int[] order = Enumerable.Range(0, Packages.Count).ToArray();

        for (int attempt = 0; attempt <= Restarts; attempt++)
        {
            if (attempt > 0) random.Shuffle(order); // Attempt 0 uses the id order.

            List<int> candidate = Relocate(InsertionRoute(order));
            double candidateCost = Cost(candidate);
            if (candidateCost < bestCost - 1e-9)
            {
                best = candidate;
                bestCost = candidateCost;
            }
        }

        return ToStops(best);
    }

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

    /// <summary>
    /// Insertion heuristic: starts with an empty route and adds the packages one by one, in the
    /// given order, each one with its pickup and delivery at the positions that add the fewest meters.
    /// </summary>
    private List<int> InsertionRoute(int[] order)
    {
        var route = new List<int>(Packages.Count * 2);
        foreach (int package in order)
        {
            InsertAtBestPlace(route, package);
        }
        return route;
    }

    /// <summary>
    /// Relocation: takes each package out of the route and puts it back at its best positions.
    /// Repeats until a full pass over the packages does not shorten the route.
    /// </summary>
    private List<int> Relocate(List<int> route)
    {
        double cost = Cost(route);
        bool improved = true;

        while (improved)
        {
            improved = false;
            for (int package = 0; package < Packages.Count; package++)
            {
                route.Remove(2 * package);     // Its pickup.
                route.Remove(2 * package + 1); // Its delivery.
                InsertAtBestPlace(route, package);

                double newCost = Cost(route);
                if (newCost < cost - 1e-9) // The 1e-9 ignores rounding noise, so the loop always ends.
                {
                    cost = newCost;
                    improved = true;
                }
            }
        }

        return route;
    }

    /// <summary>
    /// Inserts the pickup of the package before position i and its delivery before position j
    /// (i less than or equal to j), choosing the pair (i, j) that adds the fewest meters.
    /// The pickup always ends up before the delivery, so the route stays valid.
    /// </summary>
    private void InsertAtBestPlace(List<int> route, int package)
    {
        int pickup = _taskPoint[2 * package];
        int delivery = _taskPoint[2 * package + 1];

        double bestExtra = double.PositiveInfinity;
        int bestI = 0, bestJ = 0;

        for (int i = 0; i <= route.Count; i++)
        {
            int before = PointBefore(route, i);

            // Pickup and delivery together, one right after the other, before position i.
            double together = _matrix[before, pickup] + _matrix[pickup, delivery];
            if (i < route.Count)
            {
                int after = _taskPoint[route[i]];
                together += _matrix[delivery, after] - _matrix[before, after];
            }
            if (together < bestExtra)
            {
                bestExtra = together;
                bestI = i;
                bestJ = i;
            }

            // Pickup before position i and delivery later, before position j.
            double pickupExtra = ExtraMeters(route, i, pickup);
            for (int j = i + 1; j <= route.Count; j++)
            {
                double extra = pickupExtra + ExtraMeters(route, j, delivery);
                if (extra < bestExtra)
                {
                    bestExtra = extra;
                    bestI = i;
                    bestJ = j;
                }
            }
        }

        // Insert the delivery first: it goes at the higher position, so bestI is still right afterwards.
        route.Insert(bestJ, 2 * package + 1);
        route.Insert(bestI, 2 * package);
    }

    /// <summary>Extra meters of visiting the point right before position 'at' (at == route.Count means at the end).</summary>
    private double ExtraMeters(List<int> route, int at, int point)
    {
        int before = PointBefore(route, at);
        if (at == route.Count) return _matrix[before, point]; // At the end: the courier does not have to go back.

        int after = _taskPoint[route[at]];
        return _matrix[before, point] + _matrix[point, after] - _matrix[before, after];
    }

    /// <summary>Where the courier is right before doing the task at position 'at'.</summary>
    private int PointBefore(List<int> route, int at) => at == 0 ? _startPoint : _taskPoint[route[at - 1]];

    /// <summary>Same as TotalDistance, but for the route written as task numbers.</summary>
    private double Cost(List<int> route)
    {
        double total = 0;
        int current = _startPoint;
        foreach (int task in route)
        {
            total += _matrix[current, _taskPoint[task]];
            current = _taskPoint[task];
        }
        return total;
    }

    /// <summary>Stops -> task numbers.</summary>
    private List<int> ToTasks(IEnumerable<Stop> stops)
    {
        var packageNumber = new Dictionary<int, int>();
        for (int k = 0; k < Packages.Count; k++) packageNumber[Packages[k].Id] = k;

        return stops.Select(s => 2 * packageNumber[s.PackageId] + (s.Kind == StopKind.Delivery ? 1 : 0)).ToList();
    }

    /// <summary>Task numbers -> stops.</summary>
    private List<Stop> ToStops(IEnumerable<int> tasks) =>
        tasks.Select(task =>
        {
            Package package = Packages[task / 2];
            return task % 2 == 0
                ? new Stop(package.Pickup, StopKind.Pickup, package.Id)
                : new Stop(package.Delivery, StopKind.Delivery, package.Id);
        }).ToList();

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
