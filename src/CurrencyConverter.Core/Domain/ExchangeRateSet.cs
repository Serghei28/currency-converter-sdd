using System.Collections.ObjectModel;

namespace CurrencyConverter.Core.Domain;

/// <summary>
/// Origin of the active exchange rate set.
/// </summary>
public enum RateOrigin
{
    Online,
    Cache
}

/// <summary>
/// Represents one complete, validated set of official BNM exchange rates.
/// </summary>
public sealed class ExchangeRateSet
{
    private readonly Dictionary<string, CurrencyRate> _ratesByCode;

    public ExchangeRateSet(
        DateOnly effectiveDate,
        DateTimeOffset retrievedAtUtc,
        IEnumerable<CurrencyRate> rates,
        RateOrigin origin)
    {
        if (effectiveDate == default)
        {
            throw new ArgumentException("Дата курса должна быть задана.", nameof(effectiveDate));
        }

        ArgumentNullException.ThrowIfNull(rates);

        var rateList = new List<CurrencyRate>();
        var byCode = new Dictionary<string, CurrencyRate>(StringComparer.OrdinalIgnoreCase);

        foreach (var rate in rates)
        {
            ArgumentNullException.ThrowIfNull(rate);

            if (!byCode.TryAdd(rate.Code, rate))
            {
                throw new ArgumentException($"Обнаружен дублирующийся код валюты: {rate.Code}.", nameof(rates));
            }

            rateList.Add(rate);
        }

        if (rateList.Count == 0)
        {
            throw new ArgumentException("Набор курсов должен содержать хотя бы одну валюту.", nameof(rates));
        }

        EffectiveDate = effectiveDate;
        RetrievedAtUtc = retrievedAtUtc;
        Rates = new ReadOnlyCollection<CurrencyRate>(rateList);
        Origin = origin;
        _ratesByCode = byCode;
    }

    public DateOnly EffectiveDate { get; }

    public DateTimeOffset RetrievedAtUtc { get; }

    public IReadOnlyList<CurrencyRate> Rates { get; }

    public RateOrigin Origin { get; }

    public bool TryGetRate(string? currencyCode, out CurrencyRate? rate)
    {
        if (string.IsNullOrWhiteSpace(currencyCode))
        {
            rate = null;
            return false;
        }

        var normalized = currencyCode.Trim().ToUpperInvariant();
        if (_ratesByCode.TryGetValue(normalized, out rate))
        {
            return true;
        }

        if (string.Equals(normalized, CurrencyRate.BaseCurrencyCode, StringComparison.OrdinalIgnoreCase))
        {
            rate = CurrencyRate.MoldovanLeu;
            return true;
        }

        rate = null;
        return false;
    }

    public IReadOnlyList<string> GetAvailableCurrencyCodes()
    {
        var codes = new SortedSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            CurrencyRate.BaseCurrencyCode
        };

        foreach (var rate in Rates)
        {
            codes.Add(rate.Code);
        }

        return codes.ToList();
    }

    public ExchangeRateSet WithOrigin(RateOrigin origin)
    {
        return Origin == origin
            ? this
            : new ExchangeRateSet(EffectiveDate, RetrievedAtUtc, Rates, origin);
    }
}
