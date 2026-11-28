// Program.cs  (Workshop - Delivery routes: reads the files and computes the shortest paths)
// Usage: dotnet run --project Frontend -- city.txt packages.txt D
using Backend;

if (args.Length != 0 && args.Length != 3)
{
    Console.Error.WriteLine("Usage: dotnet run --project Frontend -- <city file> <packages file> <start location>");
    Console.Error.WriteLine("       (or run it without arguments to type them in the console)");
    return 1;
}

string cityPath = args.Length == 3 ? args[0] : Ask("City map file", "city.txt");
string packagesPath = args.Length == 3 ? args[1] : Ask("Packages file", "packages.txt");
string start = args.Length == 3 ? args[2].Trim() : Ask("Start location", "D");

try
{
    CityMap city = CityFile.Load(cityPath);
    List<Package> packages = PackageFile.Load(packagesPath, city.Graph);

    if (!city.Graph.ContainsVertex(start))
    {
        Console.Error.WriteLine($"The start location '{start}' does not exist in the city map.");
        return 1;
    }

    DistanceTable distances = DistanceTable.ForDeliveries(city.Graph, start, packages);

    Console.WriteLine();
    Console.WriteLine($"Start location: {start}");
    Console.WriteLine($"Packages: {packages.Count}   Locations: {city.LocationCount}   " +
                      $"Streets: {city.StreetCount} ({city.OneWayStreetCount} one-way)");
    Console.WriteLine();
    Console.WriteLine($"Dijkstra was run from {distances.Points.Count} points. Shortest paths from {start}:");

    var targets = distances.Points.Where(point => point != start).OrderBy(point => distances.Distance(start, point));
    foreach (string target in targets)
    {
        string path = string.Join(" -> ", distances.PathBetween(start, target));
        Console.WriteLine($"  {target,-3} {distances.Distance(start, target),6} m   {path}");
    }
    return 0;
}
catch (Exception ex) when (ex is DataFileException or ReachabilityException)
{
    Console.Error.WriteLine(ex.Message);
    return 1;
}
catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
{
    // FileNotFoundException is an IOException too.
    Console.Error.WriteLine($"Could not read the file: {ex.Message}");
    return 1;
}

// Asks for a value in the console; a blank answer takes the default value.
static string Ask(string prompt, string defaultValue)
{
    Console.Write($"{prompt} (blank = {defaultValue}): ");
    string input = Console.ReadLine()?.Trim() ?? "";
    return input.Length > 0 ? input : defaultValue;
}
