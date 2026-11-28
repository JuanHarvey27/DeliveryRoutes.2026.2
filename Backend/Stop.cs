// Backend/Stop.cs
namespace Backend;

/// <summary>One task of the route: at Location, pick up or deliver the package PackageId.</summary>
public readonly record struct Stop(string Location, StopKind Kind, int PackageId);
