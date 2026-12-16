namespace IhiksTaxi.DomainModel;

public class Passenger
{
	public int Id { get; set; }
	public string FullName { get; set; } = null!;
	public string Phone { get; set; } = null!;
	public string? PhoneNormalized { get; set; }
	public string? Email { get; set; }
	public string? PasswordHash { get; set; }

	public ICollection<Trip> Trips { get; set; } = new List<Trip>();
}
