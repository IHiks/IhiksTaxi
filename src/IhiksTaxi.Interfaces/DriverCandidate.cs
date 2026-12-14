namespace IhiksTaxi.Interfaces;

public sealed class DriverCandidate
{
	public int DriverId { get; init; }
	public int VehicleId { get; init; }
	public int TariffId { get; init; }
	public bool HasActiveTrip { get; init; }

	// средняя оценка водителя: у нового водителя без оценок — 5
	public double Rating { get; init; } = 5;

	// где водитель находится сейчас; null, если улица водителя неизвестна
	public GeoPoint? CurrentPoint { get; init; }
}
