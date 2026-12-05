namespace InflueConnect.SharedKernel.Observability;

public static class LogSanitizer
{
    public static string MaskCpf(string? cpf)
    {
        var digits = ExtractDigits(cpf);
        if (digits.Length < 2)
        {
            return "***.***.***-**";
        }

        return $"***.***.***-{digits[^2..]}";
    }

    public static string MaskCnpj(string? cnpj)
    {
        var digits = ExtractDigits(cnpj);
        if (digits.Length < 2)
        {
            return "**.***.***/****-**";
        }

        return $"**.***.***/****-{digits[^2..]}";
    }

    public static string MaskEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return "***@***.***";
        }

        var atIndex = email.IndexOf('@', StringComparison.Ordinal);
        if (atIndex <= 0 || atIndex >= email.Length - 1)
        {
            return "***@***.***";
        }

        var local = email[..atIndex];
        var domain = email[(atIndex + 1)..];
        var dotIndex = domain.LastIndexOf('.');
        var domainPrefix = dotIndex > 0 ? $"{domain[0]}***{domain[dotIndex..]}" : $"{domain[0]}***";

        return $"{local[0]}***@{domainPrefix}";
    }

    public static string MaskPhone(string? phone)
    {
        var digits = ExtractDigits(phone);
        if (digits.Length < 4)
        {
            return "(**) ****-****";
        }

        return $"(**) ****-{digits[^4..]}";
    }

    private static string ExtractDigits(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return string.Empty;
        }

        return new string(input.Where(char.IsDigit).ToArray());
    }
}
