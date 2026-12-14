using IhiksTaxi.BLL;
using IhiksTaxi.DomainModel;
using IhiksTaxi.Interfaces;

namespace IhiksTaxi.BLL.Tests;

public class TripReportTests
{
	private static string[] Lines(string csv) =>
		csv.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

	[Test]
	public void ToCsv_starts_with_the_column_titles()
	{
		var lines = Lines(TripReport.ToCsv(Array.Empty<TripInfo>()));

		Assert.AreEqual(1, lines.Length);
		Assert.AreEqual(
			"Дата;Откуда;Куда;Расстояние, км;Время, мин;Стоимость, руб.;Статус;Водитель;Оценка",
			lines[0]);
	}

	[Test]
	public void ToCsv_writes_a_completed_trip_with_the_russian_status()
	{
		var trip = new TripInfo
		{
			FromAddress = "Тополь",
			ToAddress = "проспект Строителей, 56",
			DistanceKm = 4m,
			DurationMin = 11,
			Cost = 250m,
			CreatedAt = new DateTime(2026, 5, 4, 18, 30, 0),
			StatusName = TripStatusNames.Completed,
			DriverName = "Иванов Иван",
			Rating = 5,
		};

		var lines = Lines(TripReport.ToCsv(new[] { trip }));

		Assert.AreEqual(2, lines.Length);
		Assert.AreEqual("04.05.2026 18:30;Тополь;проспект Строителей, 56;4;11;250;Завершена;Иванов Иван;5", lines[1]);
	}

	[Test]
	public void ToCsv_quotes_an_address_that_contains_the_separator_or_a_quote()
	{
		var trip = new TripInfo
		{
			FromAddress = "улица Ленина, 1; корпус 2",
			ToAddress = "улица \"Мира\", 3",
			CreatedAt = new DateTime(2026, 5, 4, 18, 30, 0),
			StatusName = TripStatusNames.Cancelled,
		};

		var lines = Lines(TripReport.ToCsv(new[] { trip }));

		Assert.AreEqual(2, lines.Length);
		Assert.IsTrue(lines[1].Contains("\"улица Ленина, 1; корпус 2\""));
		Assert.IsTrue(lines[1].Contains("\"улица \"\"Мира\"\", 3\""));
		Assert.IsTrue(lines[1].EndsWith(";Отменена;;"));
	}
}
