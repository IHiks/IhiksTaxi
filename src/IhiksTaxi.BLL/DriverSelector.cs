using IhiksTaxi.Interfaces;

namespace IhiksTaxi.BLL;

public static class DriverSelector
{
	// насколько километров может оказаться дальше водитель с самым плохим
	// рейтингом. Влияние мягкое: разница в десятых долях почти не заметна,
	// а большой разрыв в оценках уже перевешивает небольшое расстояние
	private const double MaxRatingPenaltyKm = 3;

	// выбираем свободного водителя нужного тарифа; ближайшего считаем по прямой линии
	// между точками улиц, чтобы не делать запрос дорожному роутеру за каждого кандидата
	public static DriverCandidate? Select(IEnumerable<DriverCandidate> candidates, int tariffId, GeoPoint? from = null)
	{
		return candidates
			.Where(candidate => candidate.TariffId == tariffId && !candidate.HasActiveTrip)
			.OrderBy(candidate => Score(candidate, from))
			.ThenBy(candidate => candidate.DriverId)
			.ThenBy(candidate => candidate.VehicleId)
			.FirstOrDefault();
	}

	private static double Score(DriverCandidate candidate, GeoPoint? from)
		=> (double)Approach(candidate, from) + RatingPenalty(candidate.Rating);

	private static decimal Approach(DriverCandidate candidate, GeoPoint? from)
	{
		if (from is null || candidate.CurrentPoint is null)
			return decimal.MaxValue / 2;

		return GeoDistance.Km(candidate.CurrentPoint.Value, from.Value);
	}

	// штраф к расстоянию по оценке. Считаем не саму оценку, а её недостачу
	// до пяти: у водителя с 4.9 почти нет штрафа, у водителя с 1 — целых три
	// километра. Квадрат делает разницу в десятых совсем незаметной
	private static double RatingPenalty(double rating)
	{
		double missing = Math.Clamp(5 - rating, 0, 4) / 4;

		return MaxRatingPenaltyKm * missing * missing;
	}
}
