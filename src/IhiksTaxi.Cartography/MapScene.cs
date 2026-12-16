namespace IhiksTaxi.Cartography;

public sealed class MapScene
{
	public MapPoint? From { get; init; }
	public string? FromName { get; init; }
	public MapPoint? To { get; init; }
	public string? ToName { get; init; }

	public string? Geometry { get; init; }

	public string? ApproachGeometry { get; init; }

	public bool Approximate { get; init; }

	public string? Status { get; init; }

	public IReadOnlyList<MapVehicle> Vehicles { get; init; } = Array.Empty<MapVehicle>();
}

public readonly record struct MapPoint(double Latitude, double Longitude);

public sealed class MapVehicle
{
	public string Id { get; init; } = "";
	public string Name { get; init; } = "";
	public string Vehicle { get; init; } = "";
	public MapPoint Point { get; init; }

	public bool Assigned { get; init; }

	public MapPoint? Target { get; init; }

	public int DurationMs { get; init; }

	public bool AlongRoute { get; init; }
	public bool AlongApproach { get; init; }
}
