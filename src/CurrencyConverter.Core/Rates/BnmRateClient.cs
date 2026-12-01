using System.Globalization;
using CurrencyConverter.Core.Domain;

namespace CurrencyConverter.Core.Rates;

/// <summary>
/// Outcome of fetching BNM exchange rates for a single requested date.
/// </summary>
public enum BnmFetchStatus
{
    Success,
    Empty,
    Malformed,
    TransportFailure
}

/// <summary>
/// Result returned by <see cref="IBnmRateClient"/>.
/// </summary>
public sealed record BnmFetchResult(
    BnmFetchStatus Status,
    ExchangeRateSet? RateSet,
    DateOnly? EffectiveDate,
    string? ErrorMessage)
{
    public static BnmFetchResult Success(ExchangeRateSet rateSet) =>
        new(BnmFetchStatus.Success, rateSet, rateSet.EffectiveDate, null);

    public static BnmFetchResult Empty(DateOnly effectiveDate) =>
        new(BnmFetchStatus.Empty, null, effectiveDate, "BNM не опубликовал курсы на указанную дату.");

    public static BnmFetchResult Malformed(string errorMessage) =>
        new(BnmFetchStatus.Malformed, null, null, errorMessage);

    public static BnmFetchResult TransportFailure(string errorMessage) =>
        new(BnmFetchStatus.TransportFailure, null, null, errorMessage);
}

/// <summary>
/// Retrieves official BNM exchange-rate XML responses for a requested calendar date.
/// </summary>
public interface IBnmRateClient
{
    Task<BnmFetchResult> FetchRatesAsync(DateOnly date, CancellationToken cancellationToken = default);
}

/// <summary>
/// HTTP client for the official National Bank of Moldova XML exchange-rate endpoint.
/// </summary>
public sealed class BnmRateClient : IBnmRateClient
{
    public const string EndpointTemplate = "https://www.bnm.md/en/official_exchange_rates?get_xml=1&date={0}";

    private readonly HttpClient _httpClient;
    private readonly BnmRateParser _parser;
    private readonly Func<DateTimeOffset> _utcNowProvider;

    public BnmRateClient(
        HttpClient httpClient,
        BnmRateParser? parser = null,
        Func<DateTimeOffset>? utcNowProvider = null)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _parser = parser ?? new BnmRateParser();
        _utcNowProvider = utcNowProvider ?? (() => DateTimeOffset.UtcNow);
    }

    public async Task<BnmFetchResult> FetchRatesAsync(DateOnly date, CancellationToken cancellationToken = default)
    {
        string formattedDate = date.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
        string requestUrl = string.Format(CultureInfo.InvariantCulture, EndpointTemplate, formattedDate);

        try
        {
            using HttpResponseMessage response = await _httpClient.GetAsync(requestUrl, cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                return BnmFetchResult.TransportFailure(
                    $"Не удалось получить курсы BNM: сервер вернул код {(int)response.StatusCode}.");
            }

            string content = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            BnmRateParseResult parseResult = _parser.Parse(content, _utcNowProvider());

            return parseResult.Status switch
            {
                BnmParseStatus.Success when parseResult.RateSet is not null =>
                    BnmFetchResult.Success(parseResult.RateSet),
                BnmParseStatus.Empty when parseResult.EffectiveDate.HasValue =>
                    BnmFetchResult.Empty(parseResult.EffectiveDate.Value),
                _ => BnmFetchResult.Malformed(
                    parseResult.ErrorMessage ?? "Ответ BNM содержит некорректные данные.")
            };
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            return BnmFetchResult.TransportFailure("Превышено время ожидания ответа от сервера BNM.");
        }
        catch (HttpRequestException)
        {
            return BnmFetchResult.TransportFailure("Отсутствует подключение к серверу BNM.");
        }
    }
}
