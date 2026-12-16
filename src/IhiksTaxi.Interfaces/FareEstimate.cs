namespace IhiksTaxi.Interfaces;

public sealed class FareEstimate
{
	public decimal DistanceKm { get; init; }
	public int DurationMin { get; init; }
	public decimal Cost { get; init; }

	public bool IsApproximate { get; init; }

	public string? Geometry { get; init; }
}
