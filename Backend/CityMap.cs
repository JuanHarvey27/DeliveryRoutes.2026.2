// Backend/CityMap.cs
namespace Backend;

/// <summary>
/// The loaded city: a directed, weighted graph (one edge per direction a street can be driven)
/// plus the street counts of the file, since a two-way street becomes two edges in the graph.
/// </summary>
public sealed record CityMap(Graph<string> Graph, int StreetCount, int OneWayStreetCount)
{
    public int LocationCount => Graph.VertexCount;
    public int TwoWayStreetCount => StreetCount - OneWayStreetCount;
}
