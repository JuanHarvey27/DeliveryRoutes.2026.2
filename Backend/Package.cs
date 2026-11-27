// Backend/Package.cs
namespace Backend;

/// <summary>A package: where it is picked up and where it must be delivered.</summary>
public readonly record struct Package(int Id, string Pickup, string Delivery);
