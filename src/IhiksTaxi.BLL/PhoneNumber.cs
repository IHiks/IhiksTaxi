namespace IhiksTaxi.BLL;

public static class PhoneNumber
{
	public static string Normalize(string? phone)
	{
		if (string.IsNullOrWhiteSpace(phone))
			return string.Empty;

		var digits = new string(phone.Where(char.IsDigit).ToArray());

		if (digits.Length == 11 && digits[0] == '8')
			digits = "7" + digits[1..];

		return digits;
	}

	public static string ToStored(string? phone)
	{
		var digits = Normalize(phone);
		return digits.Length == 0 ? string.Empty : "+" + digits;
	}

	public static string Format(string? phone)
	{
		var digits = Normalize(phone);
		if (digits.Length == 11)
			return $"+{digits[0]} ({digits[1..4]}) {digits[4..7]}-{digits[7..9]}-{digits[9..11]}";

		return ToStored(phone);
	}
}
