using IhiksTaxi.Interfaces;

namespace IhiksTaxi.BLL;

// Отчёт по поездкам пассажира в виде CSV. Только собирает текст: файл
// записывает интерфейс, поэтому функцию можно проверить тестом.
public static class TripReport
{
	// Excel с русской локалью ждёт точку с запятой между колонками
	private const char Separator = ';';

	private static readonly string[] Headers =
	{
		"Дата",
		"Откуда",
		"Куда",
		"Расстояние, км",
		"Время, мин",
		"Стоимость, руб.",
		"Статус",
		"Водитель",
		"Оценка",
	};

	public static string ToCsv(IReadOnlyList<TripInfo> trips)
	{
		var text = new System.Text.StringBuilder();
		text.AppendLine(string.Join(Separator, Headers));

		foreach (var trip in trips)
		{
			text.AppendLine(string.Join(Separator,
				Cell(trip.CreatedAt.ToString("dd.MM.yyyy HH:mm")),
				Cell(trip.FromAddress),
				Cell(trip.ToAddress),
				Cell(trip.DistanceKm.ToString("0.##")),
				Cell(trip.DurationMin?.ToString() ?? string.Empty),
				Cell(trip.Cost.ToString("0.##")),
				Cell(StatusLabels.Of(trip.StatusName)),
				Cell(trip.DriverName ?? string.Empty),
				Cell(trip.Rating?.ToString() ?? string.Empty)));
		}

		return text.ToString();
	}

	// адрес может содержать разделитель или кавычку — такой текст берём в кавычки
	private static string Cell(string value)
	{
		if (value.IndexOfAny(new[] { Separator, '"', '\n', '\r' }) < 0)
			return value;

		return $"\"{value.Replace("\"", "\"\"")}\"";
	}
}
