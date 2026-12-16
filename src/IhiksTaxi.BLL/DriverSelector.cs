using IhiksTaxi.Interfaces;

namespace IhiksTaxi.BLL;

public static class DriverSelector
{
	private const double MaxRatingPenaltyKm = 3;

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

	private static double RatingPenalty(double rating)
	{
		double missing = Math.Clamp(5 - rating, 0, 4) / 4;

		return MaxRatingPenaltyKm * missing * missing;
	}
}
