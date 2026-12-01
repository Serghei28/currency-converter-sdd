using CurrencyConverter.Core.Domain;
using CurrencyConverter.Core.Persistence;

namespace CurrencyConverter.Core.Rates;

/// <summary>
/// Result of coordinating online BNM rate lookup with the local persistent cache.
/// </summary>
public sealed record RateAvailabilityOutcome(
    RateAvailabilityState State,
    ExchangeRateSet? ActiveRateSet,
    ExchangeRateSet? OfferedCacheRateSet,
    DateOnly RequestedDate,
    string? ErrorMessage)
{
    public bool UsedFallbackDate =>
        State == RateAvailabilityState.OnlineAvailable &&
        ActiveRateSet is not null &&
        ActiveRateSet.EffectiveDate != RequestedDate;
}

/// <summary>
/// Coordinates online BNM lookups, cache persistence, and offline cache offers.
/// </summary>
public interface IRateAvailabilityService
{
    Task<RateAvailabilityOutcome> GetRatesAsync(DateOnly requestedDate, CancellationToken cancellationToken = default);
}

/// <summary>
/// Resolves online rates, persists validated sets, and offers valid cached rates on failure without overwriting cache.
/// </summary>
public sealed class RateAvailabilityService : IRateAvailabilityService
{
    private readonly IRateLookupService _lookupService;
    private readonly IRateCache _rateCache;

    public RateAvailabilityService(IRateLookupService lookupService, IRateCache rateCache)
    {
        _lookupService = lookupService ?? throw new ArgumentNullException(nameof(lookupService));
        _rateCache = rateCache ?? throw new ArgumentNullException(nameof(rateCache));
    }

    public async Task<RateAvailabilityOutcome> GetRatesAsync(
        DateOnly requestedDate,
        CancellationToken cancellationToken = default)
    {
        RateLookupResult lookupResult = await _lookupService
            .GetLatestRatesAsync(requestedDate, cancellationToken)
            .ConfigureAwait(false);

        if (lookupResult.Status == RateLookupStatus.Success && lookupResult.RateSet is not null)
        {
            ExchangeRateSet onlineSet = lookupResult.RateSet.WithOrigin(RateOrigin.Online);
            await TryPersistValidSetAsync(onlineSet, cancellationToken).ConfigureAwait(false);

            return new RateAvailabilityOutcome(
                RateAvailabilityState.OnlineAvailable,
                onlineSet,
                null,
                requestedDate,
                null);
        }

        ExchangeRateSet? cachedSet = await _rateCache.LoadAsync(cancellationToken).ConfigureAwait(false);
        if (cachedSet is not null)
        {
            return new RateAvailabilityOutcome(
                RateAvailabilityState.CacheOffered,
                null,
                cachedSet.WithOrigin(RateOrigin.Cache),
                requestedDate,
                lookupResult.ErrorMessage);
        }

        return new RateAvailabilityOutcome(
            RateAvailabilityState.Unavailable,
            null,
            null,
            requestedDate,
            lookupResult.ErrorMessage ?? "Курсы валют недоступны, а сохранённый локальный кэш отсутствует.");
    }

    private async Task TryPersistValidSetAsync(ExchangeRateSet rateSet, CancellationToken cancellationToken)
    {
        try
        {
            await _rateCache.SaveAsync(rateSet, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Keep online conversion operational even if local cache directory is read-only.
        }
    }
}
