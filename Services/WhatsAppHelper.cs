namespace JayMatajiGroups.Services;

public static class WhatsAppHelper
{
    public static string? Link(string? phone, string? message = null)
    {
        var number = NormalizeIndianMobile(phone);
        if (number is null)
            return null;

        var link = $"https://wa.me/{number}";
        return message is null ? link : $"{link}?text={Uri.EscapeDataString(message)}";
    }

    public static string ShareLink(string message)
    {
        return $"https://wa.me/?text={Uri.EscapeDataString(message)}";
    }

    public static string? NormalizeIndianMobile(string? phone)
    {
        if (phone is null)
            return null;

        var digits = new string(phone.Where(static character => character is >= '0' and <= '9').ToArray());
        if (digits.Length == 11 && digits[0] == '0')
            digits = digits[1..];
        if (digits.Length == 10)
            digits = "91" + digits;

        return digits.Length == 12 && digits.StartsWith("91", StringComparison.Ordinal)
            && digits[2] is >= '6' and <= '9'
                ? digits
                : null;
    }
}
