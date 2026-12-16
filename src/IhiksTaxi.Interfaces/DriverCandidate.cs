namespace IhiksTaxi.Interfaces;

public sealed class DriverCandidate
{
	public int DriverId { get; init; }
	public int VehicleId { get; init; }
	public int TariffId { get; init; }
	public bool HasActiveTrip { get; init; }

	public double Rating { get; init; } = 5;

	public GeoPoint? CurrentPoint { get; init; }
}
