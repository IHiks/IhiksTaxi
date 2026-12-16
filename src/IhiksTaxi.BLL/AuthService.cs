using IhiksTaxi.Interfaces;
using IhiksTaxi.DomainModel;

namespace IhiksTaxi.BLL;

public sealed class AuthService
{
	private readonly ITaxiUnitOfWorkFactory _factory;

	public AuthService(ITaxiUnitOfWorkFactory factory)
	{
		_factory = factory;
	}

	public async Task<PassengerInfo> RegisterAsync(string fullName, string phone, string password, string confirmPassword,
		CancellationToken ct = default)
	{
		var name = (fullName ?? string.Empty).Trim();

		if (name.Length < 2)
			throw new InvalidOperationException("Укажите имя пассажира.");
		if (name.Length > 120)
			throw new InvalidOperationException("Имя слишком длинное.");

		var normalized = PhoneNumber.Normalize(phone);
		if (normalized.Length < 10)
			throw new InvalidOperationException("Введите корректный номер телефона.");

		if (string.IsNullOrEmpty(password) || password.Length < 6)
			throw new InvalidOperationException("Пароль должен быть не короче 6 символов.");
		if (password != confirmPassword)
			throw new InvalidOperationException("Пароли не совпадают.");

		await using var db = await _factory.CreateAsync(ct);
		if (await db.Queries.PhoneExistsAsync(normalized, ct))
			throw new InvalidOperationException("Этот номер телефона уже зарегистрирован.");

		var hash = PasswordHasher.Hash(password);
		var passenger = new Passenger
		{
			FullName = name,
			Phone = PhoneNumber.ToStored(normalized),
			PhoneNormalized = normalized,
			PasswordHash = hash,
		};
		db.Passengers.Add(passenger);
		await db.SaveAsync(ct);

		return await db.Queries.GetPassengerAsync(passenger.Id, ct)
			?? throw new InvalidOperationException("Не удалось создать профиль.");
	}

	public async Task<PassengerInfo> LoginAsync(string phone, string password, CancellationToken ct = default)
	{
		var normalized = PhoneNumber.Normalize(phone);

		if (normalized.Length == 0 || string.IsNullOrEmpty(password))
			throw new InvalidOperationException("Введите номер телефона и пароль.");

		await using var db = await _factory.CreateAsync(ct);
		var account = await db.Queries.GetAccountByPhoneAsync(normalized, ct);

		if (account is null || !PasswordHasher.Verify(password, account.PasswordHash))
			throw new InvalidOperationException("Неверный номер телефона или пароль.");

		return await db.Queries.GetPassengerAsync(account.Id, ct)
			?? throw new InvalidOperationException("Профиль не найден.");
	}
}
