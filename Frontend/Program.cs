// Program.cs  (Workshop - Delivery routes: reads the files, plans and prints the route)
// Usage (inside the Frontend folder): dotnet run -- city.txt packages.txt D
//       (from the repository root):   dotnet run --project Frontend -- city.txt packages.txt D
using Backend;

if (args.Length != 0 && args.Length != 3)
{
    Console.Error.WriteLine("Usage: dotnet run -- <city file> <packages file> <start location>");
    Console.Error.WriteLine("       (or run it without arguments to type them in the console)");
    return 1;
}

string cityPath = FindFile(args.Length == 3 ? args[0] : Ask("City map file", "city.txt"));
string packagesPath = FindFile(args.Length == 3 ? args[1] : Ask("Packages file", "packages.txt"));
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

    var planner = new RoutePlanner(city.Graph, packages, start);
    List<Stop> route = planner.Plan();

    if (!planner.IsValid(route))
    {
        Console.Error.WriteLine("Internal error: the planned route is not valid.");
        return 1;
    }

    Console.WriteLine();
    RoutePrinter.Print(planner, city, route);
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

// Looks for the file in the current folder first and then next to the program
// (where the build copies the data files). If it is in neither, the path is kept as is,
// so the error message shows what the user typed.
static string FindFile(string path)
{
    if (File.Exists(path)) return path;
    string nextToProgram = Path.Combine(AppContext.BaseDirectory, path);
    return File.Exists(nextToProgram) ? nextToProgram : path;
}
