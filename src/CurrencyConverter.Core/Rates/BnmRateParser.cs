using System.Globalization;
using System.Xml;
using System.Xml.Linq;
using CurrencyConverter.Core.Domain;

namespace CurrencyConverter.Core.Rates;

/// <summary>
/// Outcome of parsing a BNM XML exchange-rate document.
/// </summary>
public enum BnmParseStatus
{
    Success,
    Empty,
    Malformed
}

/// <summary>
/// Result of parsing and validating a BNM XML response.
/// </summary>
public sealed record BnmRateParseResult(
    BnmParseStatus Status,
    ExchangeRateSet? RateSet,
    DateOnly? EffectiveDate,
    string? ErrorMessage)
{
    public static BnmRateParseResult Success(ExchangeRateSet rateSet) =>
        new(BnmParseStatus.Success, rateSet, rateSet.EffectiveDate, null);

    public static BnmRateParseResult Empty(DateOnly effectiveDate) =>
        new(BnmParseStatus.Empty, null, effectiveDate, "Набор курсов BNM за указанную дату пуст.");

    public static BnmRateParseResult Malformed(string errorMessage) =>
        new(BnmParseStatus.Malformed, null, null, errorMessage);
}

/// <summary>
/// Parses and strictly validates official BNM exchange-rate XML documents.
/// </summary>
public sealed class BnmRateParser
{
    public BnmRateParseResult Parse(string? xmlContent, DateTimeOffset retrievedAtUtc)
    {
        if (string.IsNullOrWhiteSpace(xmlContent))
        {
            return BnmRateParseResult.Malformed("Ответ BNM пуст.");
        }

        XDocument document;
        try
        {
            document = XDocument.Parse(xmlContent, LoadOptions.None);
        }
        catch (XmlException)
        {
            return BnmRateParseResult.Malformed("Не удалось разобрать XML-ответ BNM.");
        }

        XElement? root = document.Root;
        if (root is null || !string.Equals(root.Name.LocalName, "ValCurs", StringComparison.Ordinal))
        {
            return BnmRateParseResult.Malformed("Ответ BNM имеет некорректный корневой элемент.");
        }

        string? dateAttribute = root.Attribute("Date")?.Value;
        if (string.IsNullOrWhiteSpace(dateAttribute) ||
            !DateOnly.TryParseExact(
                dateAttribute.Trim(),
                "dd.MM.yyyy",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var effectiveDate))
        {
            return BnmRateParseResult.Malformed("В ответе BNM отсутствует или некорректна дата курса.");
        }

        var valuteElements = root.Elements("Valute").ToList();
        if (valuteElements.Count == 0)
        {
            return BnmRateParseResult.Empty(effectiveDate);
        }

        var rates = new List<CurrencyRate>(valuteElements.Count);
        var seenCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (XElement valute in valuteElements)
        {
            string? charCode = valute.Element("CharCode")?.Value?.Trim();
            string? numCode = valute.Element("NumCode")?.Value?.Trim();
            string? name = valute.Element("Name")?.Value?.Trim();
            string? nominalText = valute.Element("Nominal")?.Value?.Trim();
            string? valueText = valute.Element("Value")?.Value?.Trim();

            if (string.IsNullOrWhiteSpace(charCode) || string.IsNullOrWhiteSpace(name))
            {
                return BnmRateParseResult.Malformed("В ответе BNM обнаружена валюта с отсутствующим кодом или названием.");
            }

            string normalizedCode = charCode.ToUpperInvariant();
            if (!seenCodes.Add(normalizedCode))
            {
                return BnmRateParseResult.Malformed($"В ответе BNM обнаружен дублирующийся код валюты: {normalizedCode}.");
            }

            if (!int.TryParse(nominalText, NumberStyles.None, CultureInfo.InvariantCulture, out int nominal) || nominal <= 0)
            {
                return BnmRateParseResult.Malformed($"Некорректный номинал для валюты {normalizedCode}.");
            }

            if (string.IsNullOrWhiteSpace(valueText) ||
                !decimal.TryParse(valueText, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal valueInMdl) ||
                valueInMdl <= 0m)
            {
                return BnmRateParseResult.Malformed($"Некорректное значение курса для валюты {normalizedCode}.");
            }

            rates.Add(new CurrencyRate(normalizedCode, numCode, name, nominal, valueInMdl));
        }

        var rateSet = new ExchangeRateSet(effectiveDate, retrievedAtUtc, rates, RateOrigin.Online);
        return BnmRateParseResult.Success(rateSet);
    }
}
