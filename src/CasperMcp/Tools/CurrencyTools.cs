using System.ComponentModel;
using System.Text;
using CasperMcp.Configuration;
using CasperMcp.Helpers;
using CSPR.Cloud.Net.Clients;
using CSPR.Cloud.Net.Enums;
using CSPR.Cloud.Net.Parameters.Wrapper.Rate;
using ModelContextProtocol.Server;

namespace CasperMcp.Tools;

[McpServerToolType]
public static class CurrencyTools
{
    [McpServerTool, Description("Get the current CSPR exchange rate for a specific currency.")]
    public static async Task<string> GetCurrentCurrencyRate(
        CasperCloudRestClient client,
        CasperMcpOptions options,
        [Description("The currency ID (e.g., 1 for USD)")] string currencyId)
    {
        var endpoint = options.IsTestnet ? (INetworkEndpoint)client.Testnet : client.Mainnet;
        var result = await endpoint.Rate.GetCurrentCurrencyRateAsync(currencyId);

        if (result?.Data is null)
            return $"Currency rate not found for currency ID: {currencyId}";

        var rate = result.Data;
        var sb = new StringBuilder();
        sb.AppendLine($"## Current Currency Rate");
        sb.AppendLine($"- **Currency ID:** {rate.CurrencyId}");
        sb.AppendLine($"- **Rate:** {rate.Amount?.ToString() ?? "N/A"}");
        sb.AppendLine($"- **Timestamp:** {FormattingHelpers.FormatTimestamp(rate.Created)}");

        return sb.ToString();
    }

    [McpServerTool, Description("Get historical CSPR exchange rates for a specific currency.")]
    public static async Task<string> GetHistoricalCurrencyRates(
        CasperCloudRestClient client,
        CasperMcpOptions options,
        [Description("The currency ID (e.g., 1 for USD)")] string currencyId,
        [Description("Page number (default: 1)")] int page = 1,
        [Description("Number of results per page (default: 10, max: 250)")] int pageSize = 10)
    {
        var endpoint = options.IsTestnet ? (INetworkEndpoint)client.Testnet : client.Mainnet;
        var parameters = new RateHistoricalRequestParameters
        {
            PageNumber = page,
            PageSize = Math.Min(pageSize, 250)
        };

        var result = await endpoint.Rate.GetHistoricalCurrencyRatesAsync(currencyId, parameters);

        if (result?.Data is null || result.Data.Count == 0)
            return $"No historical rates found for currency ID: {currencyId}";

        var sb = new StringBuilder();
        sb.AppendLine($"## Historical Currency Rates (Page {page}, {result.ItemCount} total)");

        foreach (var rate in result.Data)
        {
            sb.AppendLine($"---");
            sb.AppendLine($"- **Rate:** {rate.Amount?.ToString() ?? "N/A"} | **Timestamp:** {FormattingHelpers.FormatTimestamp(rate.Created)}");
        }

        sb.AppendLine($"---");
        sb.AppendLine($"Page {page} of {result.PageCount}");

        return sb.ToString();
    }

    [McpServerTool, Description("Get a list of supported currencies for CSPR exchange rates.")]
    public static async Task<string> GetCurrencies(
        CasperCloudRestClient client,
        CasperMcpOptions options,
        [Description("Page number (default: 1)")] int page = 1,
        [Description("Number of results per page (default: 10, max: 250)")] int pageSize = 10)
    {
        var endpoint = options.IsTestnet ? (INetworkEndpoint)client.Testnet : client.Mainnet;
        var parameters = new RateCurrenciesRequestParameters
        {
            PageNumber = page,
            PageSize = Math.Min(pageSize, 250)
        };

        var result = await endpoint.Rate.GetCurrenciesAsync(parameters);

        if (result?.Data is null || result.Data.Count == 0)
            return "No currencies found.";

        var sb = new StringBuilder();
        sb.AppendLine($"## Supported Currencies (Page {page}, {result.ItemCount} total)");

        foreach (var currency in result.Data)
        {
            sb.AppendLine($"- **ID:** {currency.Id?.ToString() ?? "N/A"} | **Code:** {currency.Code ?? "N/A"} | **Type ID:** {currency.TypeId?.ToString() ?? "N/A"}");
        }

        sb.AppendLine($"---");
        sb.AppendLine($"Page {page} of {result.PageCount}");

        return sb.ToString();
    }

    [McpServerTool, Description("Get one CSPR exchange rate per day for a currency, newest first. Better than GetHistoricalCurrencyRates for a price trend or the price on a date.")]
    public static async Task<string> GetDailyCurrencyRates(
        CasperCloudRestClient client,
        CasperMcpOptions options,
        [Description("The currency ID (default: 1 for USD, see GetCurrencies)")] string currencyId = "1",
        [Description("First day to include, UTC, e.g. 2026-12-01 (optional)")] DateTime? fromDate = null,
        [Description("Last day to include, UTC, e.g. 2026-12-31 (optional)")] DateTime? toDate = null,
        [Description("Page number (default: 1)")] int page = 1,
        [Description("Number of results per page (default: 10, max: 250)")] int pageSize = 10)
    {
        var endpoint = options.IsTestnet ? (INetworkEndpoint)client.Testnet : client.Mainnet;
        var parameters = new RateDailyRequestParameters
        {
            PageNumber = page,
            PageSize = Math.Min(pageSize, 250)
        };
        parameters.FilterParameters.From = fromDate;
        parameters.FilterParameters.To = FormattingHelpers.EndOfDay(toDate);
        parameters.SortingParameters.OrderByTrackedAt = true;
        parameters.SortingParameters.SortType = SortType.Descending;

        var result = await endpoint.Rate.GetDailyCurrencyRatesAsync(currencyId, parameters);

        if (result?.Data is null || result.Data.Count == 0)
            return $"No daily rates found for currency ID: {currencyId}";

        var sb = new StringBuilder();
        sb.AppendLine($"## Daily CSPR Rates in {FormattingHelpers.CurrencyName(currencyId)} (Page {page}, {result.ItemCount} total)");

        foreach (var rate in result.Data)
            sb.AppendLine(FormattableString.Invariant($"- {rate.Created:yyyy-MM-dd}: {rate.Amount}"));

        sb.AppendLine($"---");
        sb.AppendLine($"Page {page} of {result.PageCount}");

        return sb.ToString();
    }
}
