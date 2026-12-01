using System.Globalization;
using CurrencyConverter.Core.Domain;

namespace CurrencyConverter.Core.Conversion;

/// <summary>
/// Performs nominal-aware decimal currency conversion through the MDL base.
/// </summary>
public sealed class ConversionCalculator
{
    private const int MaxDisplayedFractionalDigits = 6;

    public ConversionResult Convert(ConversionRequest request, ExchangeRateSet rateSet)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(rateSet);

        if (!rateSet.TryGetRate(request.SourceCurrency, out var sourceRate) || sourceRate is null)
        {
            throw new InvalidOperationException(
                $"Конвертация недоступна: для валюты {request.SourceCurrency} нет действительного курса в активном наборе.");
        }

        if (!rateSet.TryGetRate(request.TargetCurrency, out var targetRate) || targetRate is null)
        {
            throw new InvalidOperationException(
                $"Конвертация недоступна: для валюты {request.TargetCurrency} нет действительного курса в активном наборе.");
        }

        decimal targetAmount;
        if (string.Equals(sourceRate.Code, targetRate.Code, StringComparison.OrdinalIgnoreCase))
        {
            targetAmount = request.Amount;
        }
        else
        {
            try
            {
                decimal amountInMdl = request.Amount * sourceRate.MdlPerUnit;
                targetAmount = amountInMdl / targetRate.MdlPerUnit;
            }
            catch (OverflowException ex)
            {
                throw new InvalidOperationException(
                    "Сумма слишком велика для выполнения расчёта.",
                    ex);
            }
        }

        string displayedTargetAmount = FormatTruncated(targetAmount);

        return new ConversionResult(
            SourceAmount: request.Amount,
            SourceCurrency: sourceRate.Code,
            TargetAmount: targetAmount,
            DisplayedTargetAmount: displayedTargetAmount,
            TargetCurrency: targetRate.Code,
            EffectiveDate: rateSet.EffectiveDate,
            Origin: rateSet.Origin);
    }

    public static string FormatTruncated(decimal value)
    {
        string raw = value.ToString("0.############################", CultureInfo.InvariantCulture);
        int dotIndex = raw.IndexOf('.');
        if (dotIndex < 0)
        {
            return raw;
        }

        string integerPart = raw[..dotIndex];
        string fractionalPart = raw[(dotIndex + 1)..];
        if (fractionalPart.Length > MaxDisplayedFractionalDigits)
        {
            fractionalPart = fractionalPart[..MaxDisplayedFractionalDigits];
        }

        fractionalPart = fractionalPart.TrimEnd('0');
        return fractionalPart.Length == 0
            ? integerPart
            : $"{integerPart}.{fractionalPart}";
    }
}
