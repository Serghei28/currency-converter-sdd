namespace CurrencyConverter.Core.Domain;

/// <summary>
/// Represents the calculated conversion output together with rate date and source context.
/// </summary>
public sealed record ConversionResult(
    decimal SourceAmount,
    string SourceCurrency,
    decimal TargetAmount,
    string DisplayedTargetAmount,
    string TargetCurrency,
    DateOnly EffectiveDate,
    RateOrigin Origin);
