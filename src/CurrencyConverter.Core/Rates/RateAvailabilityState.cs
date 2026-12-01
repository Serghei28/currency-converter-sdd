namespace CurrencyConverter.Core.Rates;

/// <summary>
/// Represents the rate availability lifecycle exposed to the presentation layer.
/// </summary>
public enum RateAvailabilityState
{
    Loading,
    OnlineAvailable,
    CacheOffered,
    CacheActive,
    Unavailable
}
