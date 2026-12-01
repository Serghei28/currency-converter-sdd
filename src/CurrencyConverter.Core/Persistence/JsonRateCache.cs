using System.Globalization;
using System.Text.Json;
using CurrencyConverter.Core.Domain;

namespace CurrencyConverter.Core.Persistence;

/// <summary>
/// Persists and retrieves the latest validated exchange-rate set across application restarts.
/// </summary>
public interface IRateCache
{
    Task<ExchangeRateSet?> LoadAsync(CancellationToken cancellationToken = default);

    Task SaveAsync(ExchangeRateSet rateSet, CancellationToken cancellationToken = default);
}

/// <summary>
/// Per-user JSON cache storing one validated BNM rate set with atomic file replacement.
/// </summary>
public sealed class JsonRateCache : IRateCache
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly string _cacheFilePath;

    public JsonRateCache(string? cacheFilePath = null)
    {
        _cacheFilePath = string.IsNullOrWhiteSpace(cacheFilePath)
            ? GetDefaultCacheFilePath()
            : cacheFilePath;
    }

    public string CacheFilePath => _cacheFilePath;

    public static string GetDefaultCacheFilePath()
    {
        string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(localAppData, "BnmCurrencyConverter", "rates-cache.json");
    }

    public async Task<ExchangeRateSet?> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_cacheFilePath))
        {
            return null;
        }

        try
        {
            await using FileStream stream = new(
                _cacheFilePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                bufferSize: 4096,
                useAsync: true);

            CachedRateSetDto? dto = await JsonSerializer
                .DeserializeAsync<CachedRateSetDto>(stream, SerializerOptions, cancellationToken)
                .ConfigureAwait(false);

            return TryToDomain(dto);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            return null;
        }
    }

    public async Task SaveAsync(ExchangeRateSet rateSet, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(rateSet);

        string? directory = Path.GetDirectoryName(_cacheFilePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        CachedRateSetDto dto = ToDto(rateSet);
        if (TryToDomain(dto) is null)
        {
            throw new InvalidOperationException("Невозможно сохранить некорректный набор курсов в локальный кэш.");
        }

        string tempFilePath = $"{_cacheFilePath}.{Guid.NewGuid():N}.tmp";

        try
        {
            await using (FileStream writeStream = new(
                tempFilePath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 4096,
                useAsync: true))
            {
                await JsonSerializer
                    .SerializeAsync(writeStream, dto, SerializerOptions, cancellationToken)
                    .ConfigureAwait(false);
                await writeStream.FlushAsync(cancellationToken).ConfigureAwait(false);
            }

            File.Move(tempFilePath, _cacheFilePath, overwrite: true);
        }
        finally
        {
            if (File.Exists(tempFilePath))
            {
                try
                {
                    File.Delete(tempFilePath);
                }
                catch (IOException)
                {
                }
            }
        }
    }

    private static CachedRateSetDto ToDto(ExchangeRateSet rateSet)
    {
        return new CachedRateSetDto
        {
            EffectiveDate = rateSet.EffectiveDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            RetrievedAtUtc = rateSet.RetrievedAtUtc,
            Rates = rateSet.Rates
                .Select(rate => new CachedCurrencyRateDto
                {
                    Code = rate.Code,
                    NumericCode = rate.NumericCode,
                    Name = rate.Name,
                    Nominal = rate.Nominal,
                    ValueInMdl = rate.ValueInMdl
                })
                .ToList()
        };
    }

    private static ExchangeRateSet? TryToDomain(CachedRateSetDto? dto)
    {
        if (dto is null ||
            string.IsNullOrWhiteSpace(dto.EffectiveDate) ||
            !DateOnly.TryParseExact(
                dto.EffectiveDate,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var effectiveDate) ||
            effectiveDate == default ||
            dto.RetrievedAtUtc == default ||
            dto.Rates is null ||
            dto.Rates.Count == 0)
        {
            return null;
        }

        var rates = new List<CurrencyRate>(dto.Rates.Count);
        var seenCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (CachedCurrencyRateDto item in dto.Rates)
        {
            if (item is null ||
                string.IsNullOrWhiteSpace(item.Code) ||
                string.IsNullOrWhiteSpace(item.Name) ||
                item.Nominal <= 0 ||
                item.ValueInMdl <= 0m)
            {
                return null;
            }

            string normalizedCode = item.Code.Trim().ToUpperInvariant();
            if (!seenCodes.Add(normalizedCode))
            {
                return null;
            }

            rates.Add(new CurrencyRate(
                normalizedCode,
                item.NumericCode,
                item.Name,
                item.Nominal,
                item.ValueInMdl));
        }

        return new ExchangeRateSet(effectiveDate, dto.RetrievedAtUtc, rates, RateOrigin.Cache);
    }

    private sealed class CachedRateSetDto
    {
        public string? EffectiveDate { get; set; }

        public DateTimeOffset RetrievedAtUtc { get; set; }

        public List<CachedCurrencyRateDto>? Rates { get; set; }
    }

    private sealed class CachedCurrencyRateDto
    {
        public string? Code { get; set; }

        public string? NumericCode { get; set; }

        public string? Name { get; set; }

        public int Nominal { get; set; }

        public decimal ValueInMdl { get; set; }
    }
}
