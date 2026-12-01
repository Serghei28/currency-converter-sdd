namespace CurrencyConverter.Core.Domain;

/// <summary>
/// Represents an official BNM exchange rate quote for a currency against MDL.
/// </summary>
public sealed record CurrencyRate
{
    public const string BaseCurrencyCode = "MDL";

    public static CurrencyRate MoldovanLeu { get; } = new(
        code: BaseCurrencyCode,
        numericCode: "498",
        name: "Молдавский лей",
        nominal: 1,
        valueInMdl: 1m);

    public CurrencyRate(string code, string? numericCode, string name, int nominal, decimal valueInMdl)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException("Код валюты не может быть пустым.", nameof(code));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Название валюты не может быть пустым.", nameof(name));
        }

        if (nominal <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(nominal), "Номинал валюты должен быть положительным целым числом.");
        }

        if (valueInMdl <= 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(valueInMdl), "Курс валюты должен быть положительным числом.");
        }

        Code = code.Trim().ToUpperInvariant();
        NumericCode = string.IsNullOrWhiteSpace(numericCode) ? null : numericCode.Trim();
        Name = name.Trim();
        Nominal = nominal;
        ValueInMdl = valueInMdl;
    }

    public string Code { get; }

    public string? NumericCode { get; }

    public string Name { get; }

    public int Nominal { get; }

    public decimal ValueInMdl { get; }

    /// <summary>
    /// Normalized rate in MDL per one currency unit.
    /// </summary>
    public decimal MdlPerUnit => ValueInMdl / Nominal;
}
