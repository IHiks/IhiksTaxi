namespace IhiksTaxi.Interfaces;

public sealed class RouteResult
{
	public decimal DistanceKm { get; init; }
	public int DurationMin { get; init; }

	public string? Geometry { get; init; }

	public bool IsRoadRoute { get; init; }
}
