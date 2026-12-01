using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using CurrencyConverter.Core.Conversion;
using CurrencyConverter.Core.Domain;
using CurrencyConverter.Core.Rates;

namespace CurrencyConverter.App.ViewModels;

/// <summary>
/// View model driving the BNM currency conversion window.
/// </summary>
public sealed class CurrencyConverterViewModel : INotifyPropertyChanged
{
    private readonly IRateAvailabilityService _rateAvailabilityService;
    private readonly ConversionCalculator _calculator;
    private readonly Func<DateOnly> _todayProvider;
    private readonly RelayCommand _convertCommand;
    private readonly AsyncRelayCommand _refreshRatesCommand;
    private readonly RelayCommand _acceptCacheCommand;
    private readonly RelayCommand _declineCacheCommand;

    private ExchangeRateSet? _activeRateSet;
    private ExchangeRateSet? _offeredCacheRateSet;
    private string _amountText = string.Empty;
    private string? _selectedSourceCurrency;
    private string? _selectedTargetCurrency;
    private RateAvailabilityState _availabilityState = RateAvailabilityState.Loading;
    private string _statusMessage = "Загрузка официальных курсов BNM...";
    private string? _cacheOfferMessage;
    private string? _validationMessage = "Введите сумму для конвертации.";
    private bool _hasError;
    private bool _hasResult;
    private string _resultHeadline = string.Empty;
    private string _resultSourceText = string.Empty;
    private string _resultTargetText = string.Empty;
    private string _resultEffectiveDateText = string.Empty;
    private string _resultDataSourceText = string.Empty;
    private string _resultDisclaimerText =
        "Справочный расчёт по курсу BNM; не является гарантированной суммой банковской операции.";

    public CurrencyConverterViewModel(
        IRateAvailabilityService rateAvailabilityService,
        ConversionCalculator calculator,
        Func<DateOnly>? todayProvider = null)
    {
        _rateAvailabilityService = rateAvailabilityService
            ?? throw new ArgumentNullException(nameof(rateAvailabilityService));
        _calculator = calculator ?? throw new ArgumentNullException(nameof(calculator));
        _todayProvider = todayProvider ?? (() => DateOnly.FromDateTime(DateTime.Now));

        AvailableCurrencies = new ObservableCollection<string>();
        _convertCommand = new RelayCommand(ExecuteConvert, CanExecuteConvert);
        _refreshRatesCommand = new AsyncRelayCommand(
            LoadRatesAsync,
            () => AvailabilityState != RateAvailabilityState.Loading);
        _acceptCacheCommand = new RelayCommand(
            ExecuteAcceptCache,
            () => AvailabilityState == RateAvailabilityState.CacheOffered && _offeredCacheRateSet is not null);
        _declineCacheCommand = new RelayCommand(
            ExecuteDeclineCache,
            () => AvailabilityState == RateAvailabilityState.CacheOffered);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public ObservableCollection<string> AvailableCurrencies { get; }

    public ICommand ConvertCommand => _convertCommand;

    public ICommand RefreshRatesCommand => _refreshRatesCommand;

    public ICommand AcceptCacheCommand => _acceptCacheCommand;

    public ICommand DeclineCacheCommand => _declineCacheCommand;

    public string AmountText
    {
        get => _amountText;
        set
        {
            if (SetProperty(ref _amountText, value ?? string.Empty))
            {
                UpdateValidationState();
                _convertCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string? SelectedSourceCurrency
    {
        get => _selectedSourceCurrency;
        set
        {
            if (SetProperty(ref _selectedSourceCurrency, value))
            {
                UpdateValidationState();
                _convertCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string? SelectedTargetCurrency
    {
        get => _selectedTargetCurrency;
        set
        {
            if (SetProperty(ref _selectedTargetCurrency, value))
            {
                UpdateValidationState();
                _convertCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public RateAvailabilityState AvailabilityState
    {
        get => _availabilityState;
        private set
        {
            if (SetProperty(ref _availabilityState, value))
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsCacheOfferVisible)));
                _convertCommand.RaiseCanExecuteChanged();
                _refreshRatesCommand.RaiseCanExecuteChanged();
                _acceptCacheCommand.RaiseCanExecuteChanged();
                _declineCacheCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public bool IsCacheOfferVisible => AvailabilityState == RateAvailabilityState.CacheOffered;

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public string? CacheOfferMessage
    {
        get => _cacheOfferMessage;
        private set => SetProperty(ref _cacheOfferMessage, value);
    }

    public string? ValidationMessage
    {
        get => _validationMessage;
        private set => SetProperty(ref _validationMessage, value);
    }

    public bool HasError
    {
        get => _hasError;
        private set => SetProperty(ref _hasError, value);
    }

    public bool HasResult
    {
        get => _hasResult;
        private set => SetProperty(ref _hasResult, value);
    }

    public string ResultHeadline
    {
        get => _resultHeadline;
        private set => SetProperty(ref _resultHeadline, value);
    }

    public string ResultSourceText
    {
        get => _resultSourceText;
        private set => SetProperty(ref _resultSourceText, value);
    }

    public string ResultTargetText
    {
        get => _resultTargetText;
        private set => SetProperty(ref _resultTargetText, value);
    }

    public string ResultEffectiveDateText
    {
        get => _resultEffectiveDateText;
        private set => SetProperty(ref _resultEffectiveDateText, value);
    }

    public string ResultDataSourceText
    {
        get => _resultDataSourceText;
        private set => SetProperty(ref _resultDataSourceText, value);
    }

    public string ResultDisclaimerText
    {
        get => _resultDisclaimerText;
        private set => SetProperty(ref _resultDisclaimerText, value);
    }

    public async Task LoadRatesAsync()
    {
        AvailabilityState = RateAvailabilityState.Loading;
        _offeredCacheRateSet = null;
        CacheOfferMessage = null;
        HasError = false;
        StatusMessage = "Загрузка официальных курсов BNM...";

        DateOnly requestedDate = _todayProvider();
        RateAvailabilityOutcome outcome = await _rateAvailabilityService.GetRatesAsync(requestedDate);

        switch (outcome.State)
        {
            case RateAvailabilityState.OnlineAvailable when outcome.ActiveRateSet is not null:
                ApplyActiveRateSet(outcome.ActiveRateSet);
                AvailabilityState = RateAvailabilityState.OnlineAvailable;
                HasError = false;
                StatusMessage = outcome.UsedFallbackDate
                    ? $"Курс на {FormatDate(requestedDate)} не опубликован. Используются последние официальные курсы BNM от {FormatDate(outcome.ActiveRateSet.EffectiveDate)} (онлайн)."
                    : $"Загружены официальные курсы BNM на {FormatDate(outcome.ActiveRateSet.EffectiveDate)} (онлайн).";
                break;

            case RateAvailabilityState.CacheOffered when outcome.OfferedCacheRateSet is not null:
                ClearActiveRateSet();
                _offeredCacheRateSet = outcome.OfferedCacheRateSet;
                AvailabilityState = RateAvailabilityState.CacheOffered;
                HasError = true;
                StatusMessage = outcome.ErrorMessage ?? "Не удалось получить свежие курсы BNM.";
                CacheOfferMessage =
                    $"Обнаружен сохранённый локальный кэш курсов BNM от {FormatDate(_offeredCacheRateSet.EffectiveDate)}. Использовать сохранённые данные для конвертации?";
                break;

            default:
                ClearActiveRateSet();
                _offeredCacheRateSet = null;
                CacheOfferMessage = null;
                AvailabilityState = RateAvailabilityState.Unavailable;
                HasError = true;
                StatusMessage = outcome.ErrorMessage
                    ?? "Курсы валют недоступны: отсутствует подключение к BNM и нет сохранённого кэша.";
                break;
        }

        UpdateValidationState();
        _convertCommand.RaiseCanExecuteChanged();
        _acceptCacheCommand.RaiseCanExecuteChanged();
        _declineCacheCommand.RaiseCanExecuteChanged();
    }

    private void ExecuteAcceptCache()
    {
        if (_offeredCacheRateSet is null)
        {
            return;
        }

        ExchangeRateSet cachedSet = _offeredCacheRateSet.WithOrigin(RateOrigin.Cache);
        _offeredCacheRateSet = null;
        CacheOfferMessage = null;

        ApplyActiveRateSet(cachedSet);
        AvailabilityState = RateAvailabilityState.CacheActive;
        HasError = false;
        StatusMessage =
            $"Используются сохранённые курсы BNM из локального кэша от {FormatDate(cachedSet.EffectiveDate)}.";

        UpdateValidationState();
        _convertCommand.RaiseCanExecuteChanged();
    }

    private void ExecuteDeclineCache()
    {
        _offeredCacheRateSet = null;
        CacheOfferMessage = null;
        ClearActiveRateSet();
        AvailabilityState = RateAvailabilityState.Unavailable;
        HasError = true;
        StatusMessage =
            "Использование сохранённого кэша отклонено. Конвертация недоступна до получения курсов BNM.";

        UpdateValidationState();
        _convertCommand.RaiseCanExecuteChanged();
    }

    private void ApplyActiveRateSet(ExchangeRateSet rateSet)
    {
        _activeRateSet = rateSet;

        string? previousSource = SelectedSourceCurrency;
        string? previousTarget = SelectedTargetCurrency;

        AvailableCurrencies.Clear();
        foreach (string code in rateSet.GetAvailableCurrencyCodes())
        {
            AvailableCurrencies.Add(code);
        }

        SelectedSourceCurrency = previousSource is not null && AvailableCurrencies.Contains(previousSource)
            ? previousSource
            : AvailableCurrencies.FirstOrDefault(c => c == "EUR")
              ?? AvailableCurrencies.FirstOrDefault(c => c != CurrencyRate.BaseCurrencyCode)
              ?? AvailableCurrencies.FirstOrDefault();

        SelectedTargetCurrency = previousTarget is not null && AvailableCurrencies.Contains(previousTarget)
            ? previousTarget
            : AvailableCurrencies.FirstOrDefault(c => c == CurrencyRate.BaseCurrencyCode)
              ?? AvailableCurrencies.FirstOrDefault();
    }

    private void ClearActiveRateSet()
    {
        _activeRateSet = null;
        AvailableCurrencies.Clear();
        SelectedSourceCurrency = null;
        SelectedTargetCurrency = null;
        HasResult = false;
    }

    private bool CanExecuteConvert()
    {
        if (_activeRateSet is null)
        {
            return false;
        }

        if (!AmountParser.Parse(AmountText).IsSuccess)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(SelectedSourceCurrency) ||
            string.IsNullOrWhiteSpace(SelectedTargetCurrency))
        {
            return false;
        }

        return _activeRateSet.TryGetRate(SelectedSourceCurrency, out _) &&
               _activeRateSet.TryGetRate(SelectedTargetCurrency, out _);
    }

    private void ExecuteConvert()
    {
        if (_activeRateSet is null)
        {
            HasError = true;
            StatusMessage = "Конвертация недоступна: отсутствует активный набор курсов.";
            return;
        }

        AmountParseResult parseResult = AmountParser.Parse(AmountText);
        if (!parseResult.IsSuccess || !parseResult.Amount.HasValue)
        {
            ValidationMessage = parseResult.ErrorMessage;
            HasResult = false;
            return;
        }

        if (string.IsNullOrWhiteSpace(SelectedSourceCurrency) ||
            string.IsNullOrWhiteSpace(SelectedTargetCurrency))
        {
            ValidationMessage = "Выберите исходную и целевую валюты.";
            HasResult = false;
            return;
        }

        try
        {
            var request = new ConversionRequest(
                parseResult.Amount.Value,
                SelectedSourceCurrency,
                SelectedTargetCurrency);

            ConversionResult result = _calculator.Convert(request, _activeRateSet);

            string formattedSource = ConversionCalculator.FormatTruncated(result.SourceAmount);
            string dateText = FormatDate(result.EffectiveDate);
            string originText = result.Origin == RateOrigin.Online
                ? "Национальный банк Молдовы (BNM, онлайн)"
                : "Национальный банк Молдовы (BNM, локальный кэш)";

            ResultSourceText = $"{formattedSource} {result.SourceCurrency}";
            ResultTargetText = $"{result.DisplayedTargetAmount} {result.TargetCurrency}";
            ResultHeadline = $"{ResultSourceText} = {ResultTargetText}";
            ResultEffectiveDateText = dateText;
            ResultDataSourceText = originText;
            HasResult = true;
            HasError = false;
        }
        catch (InvalidOperationException ex)
        {
            HasResult = false;
            HasError = true;
            ValidationMessage = ex.Message;
        }
    }

    private void UpdateValidationState()
    {
        if (_activeRateSet is null)
        {
            ValidationMessage = AvailabilityState switch
            {
                RateAvailabilityState.Loading => "Ожидание загрузки курсов...",
                RateAvailabilityState.CacheOffered => "Подтвердите использование локального кэша или обновите курсы.",
                _ => "Конвертация недоступна без действительного набора курсов."
            };
            return;
        }

        AmountParseResult amountResult = AmountParser.Parse(AmountText);
        if (!amountResult.IsSuccess)
        {
            ValidationMessage = amountResult.ErrorMessage;
            return;
        }

        if (string.IsNullOrWhiteSpace(SelectedSourceCurrency) ||
            string.IsNullOrWhiteSpace(SelectedTargetCurrency))
        {
            ValidationMessage = "Выберите исходную и целевую валюты.";
            return;
        }

        if (!_activeRateSet.TryGetRate(SelectedSourceCurrency, out _) ||
            !_activeRateSet.TryGetRate(SelectedTargetCurrency, out _))
        {
            ValidationMessage = "Конвертация недоступна для выбранной валюты.";
            return;
        }

        ValidationMessage = null;
    }

    private static string FormatDate(DateOnly date) =>
        date.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);

    private bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        return true;
    }

    private sealed class RelayCommand : ICommand
    {
        private readonly Action _execute;
        private readonly Func<bool>? _canExecute;

        public RelayCommand(Action execute, Func<bool>? canExecute = null)
        {
            _execute = execute;
            _canExecute = canExecute;
        }

        public event EventHandler? CanExecuteChanged;

        public bool CanExecute(object? parameter) => _canExecute?.Invoke() ?? true;

        public void Execute(object? parameter) => _execute();

        public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }

    private sealed class AsyncRelayCommand : ICommand
    {
        private readonly Func<Task> _executeAsync;
        private readonly Func<bool>? _canExecute;
        private bool _isRunning;

        public AsyncRelayCommand(Func<Task> executeAsync, Func<bool>? canExecute = null)
        {
            _executeAsync = executeAsync;
            _canExecute = canExecute;
        }

        public event EventHandler? CanExecuteChanged;

        public bool CanExecute(object? parameter) => !_isRunning && (_canExecute?.Invoke() ?? true);

        public async void Execute(object? parameter)
        {
            if (!CanExecute(parameter))
            {
                return;
            }

            _isRunning = true;
            RaiseCanExecuteChanged();
            try
            {
                await _executeAsync();
            }
            finally
            {
                _isRunning = false;
                RaiseCanExecuteChanged();
            }
        }

        public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}
