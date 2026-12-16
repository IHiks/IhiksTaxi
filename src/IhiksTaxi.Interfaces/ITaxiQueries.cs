namespace IhiksTaxi.Interfaces;

public interface ITaxiQueries
{
	Task<IReadOnlyList<TariffInfo>> GetTariffsAsync(CancellationToken ct = default);

	Task<TariffInfo?> GetTariffAsync(int tariffId, CancellationToken ct = default);

	Task<IReadOnlyList<StreetInfo>> GetStreetsAsync(CancellationToken ct = default);

	Task<PassengerInfo?> GetPassengerAsync(int passengerId, CancellationToken ct = default);

	Task<bool> PhoneExistsAsync(string normalizedPhone, CancellationToken ct = default);

	Task<PassengerAccount?> GetAccountByPhoneAsync(string normalizedPhone, CancellationToken ct = default);

	Task<TripInfo?> GetTripAsync(int tripId, CancellationToken ct = default);

	Task<TripInfo?> GetActiveTripAsync(int passengerId, CancellationToken ct = default);

	Task<IReadOnlyList<TripInfo>> GetHistoryAsync(int passengerId, CancellationToken ct = default);

	Task<IReadOnlyList<DriverCandidate>> GetDriverCandidatesAsync(int tariffId, CancellationToken ct = default);

	Task<IReadOnlyList<DriverMapPoint>> GetDriverMapPointsAsync(CancellationToken ct = default);
}
