namespace IhiksTaxi.Interfaces;

public interface IRouteService
{
	Task<RouteResult> GetRouteAsync(GeoPoint from, GeoPoint to, CancellationToken ct = default);
}
