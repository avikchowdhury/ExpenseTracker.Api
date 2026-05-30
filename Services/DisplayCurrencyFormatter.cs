using System.Globalization;
using Microsoft.AspNetCore.Http;

namespace ExpenseTracker.Api.Services;

public sealed class DisplayCurrencyFormatter
{
    private const string LocaleHeaderName = "X-Display-Locale";
    private const string CurrencyHeaderName = "X-Display-Currency";
    private const string ExchangeRateHeaderName = "X-Display-Exchange-Rate";
    private const string DefaultLocale = "en-US";

    private readonly IHttpContextAccessor? _httpContextAccessor;

    public DisplayCurrencyFormatter(IHttpContextAccessor? httpContextAccessor = null)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public string FormatFromBase(decimal amount, string format = "C2")
    {
        var preference = ResolvePreference();
        var culture = (CultureInfo)preference.Culture.Clone();
        culture.NumberFormat.CurrencySymbol = preference.CurrencySymbol;

        var converted = amount * preference.ExchangeRate;
        return converted.ToString(format, culture);
    }

    private DisplayCurrencyPreference ResolvePreference()
    {
        var headers = _httpContextAccessor?.HttpContext?.Request?.Headers;
        var locale = headers?[LocaleHeaderName].ToString();
        var currencyCode = headers?[CurrencyHeaderName].ToString();
        var exchangeRateRaw = headers?[ExchangeRateHeaderName].ToString();

        var culture = CreateCulture(locale);
        var currencySymbol = ResolveCurrencySymbol(currencyCode, culture);
        var exchangeRate = ResolveExchangeRate(exchangeRateRaw, currencyCode);

        return new DisplayCurrencyPreference(culture, currencySymbol, exchangeRate);
    }

    private static CultureInfo CreateCulture(string? locale)
    {
        if (!string.IsNullOrWhiteSpace(locale))
        {
            try
            {
                return new CultureInfo(locale);
            }
            catch (CultureNotFoundException)
            {
            }
        }

        return new CultureInfo(DefaultLocale);
    }

    private static string ResolveCurrencySymbol(string? currencyCode, CultureInfo culture)
    {
        return currencyCode?.Trim().ToUpperInvariant() switch
        {
            "INR" => "\u20B9",
            "USD" => "$",
            { Length: > 0 } code => code,
            _ => culture.NumberFormat.CurrencySymbol
        };
    }

    private static decimal ResolveExchangeRate(string? exchangeRateRaw, string? currencyCode)
    {
        if (decimal.TryParse(
                exchangeRateRaw,
                NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
                CultureInfo.InvariantCulture,
                out var exchangeRate) &&
            exchangeRate > 0)
        {
            return exchangeRate;
        }

        return string.Equals(currencyCode, "INR", StringComparison.OrdinalIgnoreCase)
            ? 94m
            : 1m;
    }

    private readonly record struct DisplayCurrencyPreference(
        CultureInfo Culture,
        string CurrencySymbol,
        decimal ExchangeRate);
}
