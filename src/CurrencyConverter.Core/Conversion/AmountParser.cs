using System.Globalization;
using System.Text.RegularExpressions;

namespace CurrencyConverter.Core.Conversion;

/// <summary>
/// Result of validating and parsing a user-entered conversion amount.
/// </summary>
public sealed record AmountParseResult(bool IsSuccess, decimal? Amount, string? ErrorMessage)
{
    public static AmountParseResult Success(decimal amount) => new(true, amount, null);

    public static AmountParseResult Failure(string errorMessage) => new(false, null, errorMessage);
}

/// <summary>
/// Validates and parses positive user amounts accepting comma or period as the sole decimal separator.
/// </summary>
public static partial class AmountParser
{
    [GeneratedRegex(@"^\d+([.,]\d+)?$", RegexOptions.CultureInvariant)]
    private static partial Regex ValidAmountPattern();

    public static AmountParseResult Parse(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return AmountParseResult.Failure("Введите сумму для конвертации.");
        }

        var trimmed = input.Trim();
        if (!ValidAmountPattern().IsMatch(trimmed))
        {
            return AmountParseResult.Failure(
                "Введите положительное число без разделителей разрядов (допускается одна точка или запятая).");
        }

        var normalized = trimmed.Replace(',', '.');
        if (!decimal.TryParse(
                normalized,
                NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,
                out var amount))
        {
            return AmountParseResult.Failure("Введённая сумма превышает допустимый числовой диапазон.");
        }

        if (amount <= 0m)
        {
            return AmountParseResult.Failure("Сумма должна быть больше нуля.");
        }

        return AmountParseResult.Success(amount);
    }
}
