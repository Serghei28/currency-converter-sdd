using CurrencyConverter.Core.Domain;

namespace CurrencyConverter.Core.Rates;

/// <summary>
/// Outcome of looking up the latest published BNM rate set starting from a requested date.
/// </summary>
public enum RateLookupStatus
{
    Success,
    Malformed,
    TransportFailure,
    Unavailable
}

/// <summary>
/// Result returned by <see cref="IRateLookupService"/>.
/// </summary>
public sealed record RateLookupResult(
    RateLookupStatus Status,
    ExchangeRateSet? RateSet,
    DateOnly RequestedDate,
    string? ErrorMessage)
{
    public bool UsedFallbackDate =>
        Status == RateLookupStatus.Success &&
        RateSet is not null &&
        RateSet.EffectiveDate != RequestedDate;

    public static RateLookupResult Success(ExchangeRateSet rateSet, DateOnly requestedDate) =>
        new(RateLookupStatus.Success, rateSet, requestedDate, null);

    public static RateLookupResult Malformed(DateOnly requestedDate, string errorMessage) =>
        new(RateLookupStatus.Malformed, null, requestedDate, errorMessage);

    public static RateLookupResult TransportFailure(DateOnly requestedDate, string errorMessage) =>
        new(RateLookupStatus.TransportFailure, null, requestedDate, errorMessage);

    public static RateLookupResult Unavailable(DateOnly requestedDate, string errorMessage) =>
        new(RateLookupStatus.Unavailable, null, requestedDate, errorMessage);
}

/// <summary>
/// Resolves the latest published BNM exchange rate set by falling back to prior calendar dates on empty responses.
/// </summary>
public interface IRateLookupService
{
    Task<RateLookupResult> GetLatestRatesAsync(DateOnly requestedDate, CancellationToken cancellationToken = default);
}

/// <summary>
/// Queries BNM starting at the requested date and walks backward only when BNM returns a well-formed empty rate set.
/// </summary>
public sealed class RateLookupService : IRateLookupService
{
    private readonly IBnmRateClient _rateClient;

    public RateLookupService(IBnmRateClient rateClient)
    {
        _rateClient = rateClient ?? throw new ArgumentNullException(nameof(rateClient));
    }

    public async Task<RateLookupResult> GetLatestRatesAsync(
        DateOnly requestedDate,
        CancellationToken cancellationToken = default)
    {
        DateOnly currentDate = requestedDate;

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            BnmFetchResult fetchResult = await _rateClient
                .FetchRatesAsync(currentDate, cancellationToken)
                .ConfigureAwait(false);

            switch (fetchResult.Status)
            {
                case BnmFetchStatus.Success when fetchResult.RateSet is not null:
                    return RateLookupResult.Success(fetchResult.RateSet, requestedDate);

                case BnmFetchStatus.Empty:
                    if (currentDate == DateOnly.MinValue)
                    {
                        return RateLookupResult.Unavailable(
                            requestedDate,
                            "Не найден ни один опубликованный набор курсов BNM.");
                    }

                    currentDate = currentDate.AddDays(-1);
                    break;

                case BnmFetchStatus.Malformed:
                    return RateLookupResult.Malformed(
                        requestedDate,
                        fetchResult.ErrorMessage ?? "Ответ BNM содержит некорректные данные.");

                case BnmFetchStatus.TransportFailure:
                default:
                    return RateLookupResult.TransportFailure(
                        requestedDate,
                        fetchResult.ErrorMessage ?? "Отсутствует подключение к серверу BNM.");
            }
        }
    }
}
