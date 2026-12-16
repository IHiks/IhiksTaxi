namespace IhiksTaxi.Interfaces;

public interface IGeocoder
{
	Task<IReadOnlyList<GeocodeResult>> SearchAsync(string street, string house, CancellationToken ct = default);
}
