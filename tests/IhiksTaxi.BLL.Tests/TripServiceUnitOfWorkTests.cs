using IhiksTaxi.BLL;
using IhiksTaxi.DomainModel;
using IhiksTaxi.Interfaces;

namespace IhiksTaxi.BLL.Tests;

public class TripServiceUnitOfWorkTests
{
	private static FakeTaxiUnitOfWork Store()
	{
		var db = new FakeTaxiUnitOfWork();
		db.Tariffs.Add(new TariffInfo { Id = 1, BaseCost = 100, RatePerKm = 20, RatePerMinute = 5, DemandFactorDefault = 1 });
		return db;
	}

	private static TripService Service(FakeTaxiUnitOfWork db)
		=> new(db, new Routes(), new FakeGeocoder(Array.Empty<GeocodeResult>()));

	private static Task<TripInfo> Create(FakeTaxiUnitOfWork db)
		=> Service(db).CreateTripAsync(1, 1, ("Ленина", "1", new GeoPoint(57, 40.9)),
			("Советская", "10", new GeoPoint(57.05, 41)));

	[Test]
	public async Task Order_without_driver_is_saved_as_searching_and_committed()
	{
		var db = Store();
		var trip = await Create(db);
		Assert.AreEqual(TripStatusNames.SearchingDriver, trip.StatusName);
		Assert.AreEqual(230m, trip.Cost);
		Assert.AreEqual(1, db.BeginCount);
		Assert.AreEqual(1, db.CommitCount);
	}

	[Test]
	public async Task Order_assigns_the_selected_driver_before_commit()
	{
		var db = Store();
		db.Candidates.Add(new DriverCandidate { DriverId = 7, VehicleId = 4, TariffId = 1, Rating = 5, CurrentPoint = new GeoPoint(57, 40.9) });
		var trip = await Create(db);
		Assert.AreEqual(7, trip.DriverId);
		Assert.AreEqual(TripStatusNames.DriverAssigned, trip.StatusName);
		Assert.AreEqual(1, db.CommitCount);
	}

	[Test]
	public void Assignment_failure_does_not_commit_the_order()
	{
		var db = Store();
		db.FailAssignment = true;
		db.Candidates.Add(new DriverCandidate { DriverId = 7, VehicleId = 4, TariffId = 1, Rating = 5 });
		Assert.ThrowsAsync<InvalidOperationException>(() => Create(db));
		Assert.AreEqual(0, db.CommitCount);
	}

	[Test]
	public void Searching_order_cannot_advance_without_assignment()
	{
		var db = Store();
		db.TripRows.Add(new Trip { Id = 1, TripStatusId = db.StatusRows.Items.Single(s => s.Name == TripStatusNames.SearchingDriver).Id });
		Assert.ThrowsAsync<InvalidOperationException>(() => Service(db).AdvanceAsync(1));
		Assert.AreEqual(0, db.SaveCount);
	}

	private sealed class Routes : IRouteService
	{
		public Task<RouteResult> GetRouteAsync(GeoPoint from, GeoPoint to, CancellationToken ct = default)
			=> Task.FromResult(new RouteResult { DistanceKm = 4, DurationMin = 10, IsRoadRoute = true });
	}

	[Test]
	public async Task Cancellation_saves_the_terminal_status()
	{
		var db = Store();
		db.TripRows.Add(new Trip { Id = 1, TripStatusId = db.StatusRows.Items.Single(s => s.Name == TripStatusNames.DriverArriving).Id });
		var trip = await Service(db).CancelAsync(1);
		Assert.AreEqual(TripStatusNames.Cancelled, trip.StatusName);
		Assert.AreEqual(1, db.SaveCount);
	}

	[Test]
	public void Cancellation_after_pickup_is_not_saved()
	{
		var db = Store();
		db.TripRows.Add(new Trip { Id = 1, TripStatusId = db.StatusRows.Items.Single(s => s.Name == TripStatusNames.PassengerPickedUp).Id });
		Assert.ThrowsAsync<InvalidOperationException>(() => Service(db).CancelAsync(1));
		Assert.AreEqual(0, db.SaveCount);
	}

	[Test]
	public async Task Rating_is_added_then_updated_for_the_same_trip()
	{
		var db = Store();
		db.TripRows.Add(new Trip { Id = 1, DriverId = 7, TripStatusId = db.StatusRows.Items.Single(s => s.Name == TripStatusNames.Completed).Id });
		await Service(db).RateAsync(1, 5);
		await Service(db).RateAsync(1, 4);
		Assert.AreEqual(1, db.RatingRows.Items.Count);
		Assert.AreEqual(4, db.RatingRows.Items.Single().Rate);
		Assert.AreEqual(7, db.RatingRows.Items.Single().DriverId);
		Assert.AreEqual(2, db.SaveCount);
	}
}
