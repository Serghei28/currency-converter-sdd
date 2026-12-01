namespace CurrencyConverter.Core.Domain;

/// <summary>
/// Represents a validated user conversion request.
/// </summary>
public sealed record ConversionRequest
{
    public ConversionRequest(decimal amount, string sourceCurrency, string targetCurrency)
    {
        if (amount <= 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "Сумма для конвертации должна быть больше нуля.");
        }

        if (string.IsNullOrWhiteSpace(sourceCurrency))
        {
            throw new ArgumentException("Исходная валюта должна быть выбрана.", nameof(sourceCurrency));
        }

        if (string.IsNullOrWhiteSpace(targetCurrency))
        {
            throw new ArgumentException("Целевая валюта должна быть выбрана.", nameof(targetCurrency));
        }

        Amount = amount;
        SourceCurrency = sourceCurrency.Trim().ToUpperInvariant();
        TargetCurrency = targetCurrency.Trim().ToUpperInvariant();
    }

    public decimal Amount { get; }

    public string SourceCurrency { get; }

    public string TargetCurrency { get; }
}
