namespace IhiksTaxi.Interfaces;

public sealed class MapCar
{
	public int DriverId { get; init; }
	public string Name { get; init; } = null!;
	public string Vehicle { get; init; } = null!;
	public GeoPoint Point { get; init; }

	public bool IsAssigned { get; init; }

	public GeoPoint? Target { get; init; }

	public int DurationMs { get; init; }

	public bool AlongRoute { get; init; }

	public bool AlongApproach { get; init; }
}
