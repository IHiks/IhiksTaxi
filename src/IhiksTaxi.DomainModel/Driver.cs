namespace IhiksTaxi.DomainModel;

public class Driver
{
	public int Id { get; set; }
	public string FullName { get; set; } = null!;
	public string Phone { get; set; } = null!;
	public int ExperienceYears { get; set; }
	public string Category { get; set; } = null!;

	// улица, на которой водитель находится сейчас (для подбора ближайшего)
	public int? CurrentStreetId { get; set; }

	// средняя оценка водителя по завершённым поездкам; пока оценок нет —
	// считаем её максимальной, чтобы новый водитель не получал штраф
	public double AverageRating => Ratings.Count == 0 ? 5 : Ratings.Average(rating => rating.Rate);

	public Street? CurrentStreet { get; set; }
	public ICollection<Vehicle> Vehicles { get; set; } = new List<Vehicle>();
	public ICollection<Trip> Trips { get; set; } = new List<Trip>();
	public ICollection<Rating> Ratings { get; set; } = new List<Rating>();
}
