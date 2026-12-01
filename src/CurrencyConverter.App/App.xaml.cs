using System.Net.Http;
using System.Windows;
using CurrencyConverter.App.ViewModels;
using CurrencyConverter.App.Views;
using CurrencyConverter.Core.Conversion;
using CurrencyConverter.Core.Persistence;
using CurrencyConverter.Core.Rates;

namespace CurrencyConverter.App;

/// <summary>
/// Application entry point configuring services and displaying the main window.
/// </summary>
public partial class App : Application
{
    private HttpClient? _httpClient;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(15)
        };

        var parser = new BnmRateParser();
        var rateClient = new BnmRateClient(_httpClient, parser);
        var rateLookupService = new RateLookupService(rateClient);
        var rateCache = new JsonRateCache();
        var availabilityService = new RateAvailabilityService(rateLookupService, rateCache);
        var calculator = new ConversionCalculator();
        var viewModel = new CurrencyConverterViewModel(availabilityService, calculator);

        var mainWindow = new MainWindow
        {
            DataContext = viewModel
        };

        mainWindow.Loaded += async (_, _) => await viewModel.LoadRatesAsync();
        MainWindow = mainWindow;
        mainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _httpClient?.Dispose();
        base.OnExit(e);
    }
}
