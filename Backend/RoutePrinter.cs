// Backend/RoutePrinter.cs
using System.Globalization;

namespace Backend;

/// <summary>
/// Prints the route as a numbered list of stops, for a non technical reader. Consecutive tasks at
/// the same location are grouped in one stop (deliveries first, then pickups), and the locations
/// the courier only passes through appear only in the "Path:" line.
/// </summary>
public static class RoutePrinter
{
    public static void Print(RoutePlanner planner, CityMap city, IReadOnlyList<Stop> route)
    {
        Console.WriteLine($"Start location: {planner.Start}");
        Console.WriteLine($"Packages: {planner.Packages.Count}   Locations: {city.LocationCount}   " +
                          $"Streets: {city.StreetCount} ({city.OneWayStreetCount} one-way)");
        Console.WriteLine();

        double total = 0;
        string current = planner.Start;
        int stopNumber = 0;
        int index = 0;

        while (index < route.Count)
        {
            // Take every consecutive task at the same location: they are a single stop.
            string location = route[index].Location;
            var tasks = new List<Stop>();
            while (index < route.Count && route[index].Location == location)
            {
                tasks.Add(route[index]);
                index++;
            }

            double meters = planner.Distance(current, location);
            total += meters;
            stopNumber++;

            if (location == current)
            {
                // Already there (for example, a pickup at the start location): no travel.
                Console.WriteLine($"{stopNumber,2}. At {location}: {DescribeTasks(tasks)}.");
            }
            else
            {
                Console.WriteLine($"{stopNumber,2}. Go from {current} to {location} ({FormatMeters(meters)} m): {DescribeTasks(tasks)}.");
                Console.WriteLine($"      Path: {string.Join(" -> ", planner.PathBetween(current, location))}");
            }
            current = location;
        }

        // The total printed must be the sum of the legs printed above.
        if (Math.Abs(total - planner.TotalDistance(route)) > 1e-6)
        {
            throw new InvalidOperationException("The sum of the legs does not match the total distance of the route.");
        }

        Console.WriteLine();
        Console.WriteLine("All packages were picked up and delivered.");
        Console.WriteLine($"Total distance: {(total / 1000).ToString("F2", CultureInfo.InvariantCulture)} km");
    }

    /// <summary>For example: "deliver packages 14 and 15 and pick up package 27".</summary>
    private static string DescribeTasks(List<Stop> tasks)
    {
        var deliveries = tasks.Where(t => t.Kind == StopKind.Delivery).Select(t => t.PackageId).Order().ToList();
        var pickups = tasks.Where(t => t.Kind == StopKind.Pickup).Select(t => t.PackageId).Order().ToList();

        var actions = new List<string>();
        if (deliveries.Count > 0) actions.Add($"deliver {DescribePackages(deliveries)}");
        if (pickups.Count > 0) actions.Add($"pick up {DescribePackages(pickups)}");
        return string.Join(" and ", actions);
    }

    /// <summary>"package 7", "packages 14 and 15" or "packages 1, 2 and 3".</summary>
    private static string DescribePackages(List<int> ids)
    {
        if (ids.Count == 1) return $"package {ids[0]}";
        return $"packages {string.Join(", ", ids.Take(ids.Count - 1))} and {ids[^1]}";
    }

    private static string FormatMeters(double meters) => meters.ToString("0.##", CultureInfo.InvariantCulture);
}
