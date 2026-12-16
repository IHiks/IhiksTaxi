namespace IhiksTaxi.Interfaces;

public sealed class GeocodeResult
{
	public string DisplayName { get; init; } = null!;
	public GeoPoint Point { get; init; }
	public bool Exact { get; init; }
	public bool FromStreetFallback { get; init; }
	public bool FromPlaceIndex { get; init; }

	public override string ToString() => DisplayName;
}
