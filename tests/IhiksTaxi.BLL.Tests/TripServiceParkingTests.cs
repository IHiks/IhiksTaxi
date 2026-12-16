using IhiksTaxi.BLL;
using IhiksTaxi.Interfaces;
using IhiksTaxi.DomainModel;

namespace IhiksTaxi.BLL.Tests;

public class TripServiceParkingTests
{
	private static FakeTaxiUnitOfWork Store(string status, int? driverId = 7)
	{
		var db = new FakeTaxiUnitOfWork();
		db.TripRows.Add(new Trip
		{
			Id = 1, DriverId = driverId, TariffId = 1,
			FromAddress = "ул. Ленина, 1", ToAddress = "ул. Советская, 10",
			TripStatusId = db.StatusRows.Items.Single(s => s.Name == status).Id,
		});
		db.DriverRows.Add(new Driver { Id = 7, CurrentStreetId = 1 });
		db.Streets.Add(new StreetInfo { Id = 1, Name = "Ленина", Latitude = 57.00m, Longitude = 40.90m });
		db.Streets.Add(new StreetInfo { Id = 2, Name = "Советская", Latitude = 57.05m, Longitude = 41.00m });
		return db;
	}

	private static TripService Service(FakeTaxiUnitOfWork db, GeoPoint? destination)
		=> new(db, new StubRouteService(), new FakeGeocoder(destination is null
			? Array.Empty<GeocodeResult>()
			: new[] { new GeocodeResult { DisplayName = "точка назначения", Point = destination.Value, Exact = true } }));

	[Test]
	public async Task Completing_a_trip_parks_the_driver_at_the_destination_street()
	{
		var db = Store(TripStatusNames.InProgress);
		var trip = await Service(db, new GeoPoint(57.05, 41.00)).AdvanceAsync(1);
		Assert.AreEqual(TripStatusNames.Completed, trip.StatusName);
		Assert.AreEqual(2, db.DriverRows.Items.Single().CurrentStreetId);
		Assert.AreEqual(1, db.SaveCount);
	}

	[Test]
	public async Task Parking_picks_the_street_closest_to_the_destination()
	{
		var db = Store(TripStatusNames.InProgress);
		await Service(db, new GeoPoint(57.001, 40.901)).AdvanceAsync(1);
		Assert.AreEqual(1, db.DriverRows.Items.Single().CurrentStreetId);
	}

	[Test]
	public async Task The_driver_is_not_moved_until_the_trip_completes()
	{
		var db = Store(TripStatusNames.DriverAssigned);
		var trip = await Service(db, new GeoPoint(57.05, 41.00)).AdvanceAsync(1);
		Assert.AreEqual(TripStatusNames.DriverArriving, trip.StatusName);
		Assert.AreEqual(1, db.DriverRows.Items.Single().CurrentStreetId);
	}

	[Test]
	public async Task Completing_a_trip_without_a_driver_moves_nobody()
	{
		var db = Store(TripStatusNames.InProgress, null);
		var trip = await Service(db, new GeoPoint(57.05, 41.00)).AdvanceAsync(1);
		Assert.AreEqual(TripStatusNames.Completed, trip.StatusName);
		Assert.AreEqual(1, db.DriverRows.Items.Single().CurrentStreetId);
	}

	[Test]
	public async Task Parking_is_skipped_when_the_destination_cannot_be_resolved()
	{
		var db = Store(TripStatusNames.InProgress);
		db.TripRows.Items.Single().ToAddress = "Неизвестная улица, 1";
		await Service(db, null).AdvanceAsync(1);
		Assert.AreEqual(1, db.DriverRows.Items.Single().CurrentStreetId);
	}

	[Test]
	public void Parking_failure_does_not_call_save()
	{
		var db = Store(TripStatusNames.InProgress);
		db.FailStreets = true;
		Assert.ThrowsAsync<InvalidOperationException>(() => Service(db, new GeoPoint(57.05, 41.00)).AdvanceAsync(1));
		Assert.AreEqual(0, db.SaveCount);
	}

	private sealed class StubRouteService : IRouteService
	{
		public Task<RouteResult> GetRouteAsync(GeoPoint from, GeoPoint to, CancellationToken ct = default)
			=> Task.FromResult(new RouteResult { DistanceKm = 4m, DurationMin = 10 });
	}
}
