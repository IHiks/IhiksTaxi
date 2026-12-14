using IhiksTaxi.Interfaces;
using IhiksTaxi.Cartography;

namespace IhiksTaxi.UI;

// Связка между состоянием поездки и библиотекой карты: переводит MapState
// в MapScene. Сам показ карты (HTML, JavaScript, Leaflet) — внутри библиотеки.
public sealed class RouteMapPresenter
{
	private readonly MapPublisher _map;

	public RouteMapPresenter(MapPublisher map) => _map = map;

	public bool HasMap => _map.IsReady;

	public string? Source => _map.PageUrl;

	public void Update(MapState state)
	{
		_map.Show(new MapScene
		{
			From = ToPoint(state.From),
			To = ToPoint(state.To),
			FromName = state.FromName,
			ToName = state.ToName,
			Geometry = state.Geometry,
			ApproachGeometry = state.ApproachGeometry,
			Approximate = state.IsApproximate,
			Status = state.StatusName,
			Vehicles = state.Cars.Select(car => new MapVehicle
			{
				Id = car.DriverId.ToString(),
				Name = car.Name,
				Vehicle = car.Vehicle,
				Point = new MapPoint(car.Point.Latitude, car.Point.Longitude),
				Assigned = car.IsAssigned,
				Target = ToPoint(car.Target),
				DurationMs = car.DurationMs,
				AlongRoute = car.AlongRoute,
				AlongApproach = car.AlongApproach,
			}).ToList(),
		});
	}

	private static MapPoint? ToPoint(GeoPoint? point)
		=> point is null ? null : new MapPoint(point.Value.Latitude, point.Value.Longitude);
}
