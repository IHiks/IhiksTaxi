namespace IhiksTaxi.Interfaces;

public sealed class MapState
{
	public GeoPoint? From { get; init; }
	public string? FromName { get; init; }
	public GeoPoint? To { get; init; }
	public string? ToName { get; init; }

	public string? Geometry { get; init; }

	public string? ApproachGeometry { get; init; }

	public bool IsApproximate { get; init; }

	public IReadOnlyList<MapCar> Cars { get; init; } = Array.Empty<MapCar>();

	public string? StatusName { get; init; }
}
