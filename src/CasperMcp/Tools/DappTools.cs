using System.ComponentModel;
using System.Text;
using CasperMcp.Configuration;
using CasperMcp.Helpers;
using CSPR.Cloud.Net.Clients;
using CSPR.Cloud.Net.Enums;
using CSPR.Cloud.Net.Parameters.Wrapper.Dapp;
using ModelContextProtocol.Server;

namespace CasperMcp.Tools;

[McpServerToolType]
public static class DappTools
{
    [McpServerTool, Description("Get the dApps on the Casper Network, most active first, with how many transactions each had recently. Can search by name.")]
    public static async Task<string> GetDapps(
        CasperCloudRestClient client,
        CasperMcpOptions options,
        [Description("Only dApps matching this text (optional)")] string? search = null,
        [Description("Count transactions over this many past days (default: 30, max: 365)")] int activityDays = 30,
        [Description("Page number (default: 1)")] int page = 1,
        [Description("Number of results per page (default: 10, max: 250)")] int pageSize = 10)
    {
        var days = Math.Clamp(activityDays, 1, 365);
        var endpoint = options.IsTestnet ? (INetworkEndpoint)client.Testnet : client.Mainnet;
        var parameters = new DappsRequestParameters
        {
            PageNumber = page,
            PageSize = Math.Min(pageSize, 250)
        };
        parameters.FilterParameters.Search = search!;
        // The API only sorts by activity when the count itself is requested.
        parameters.OptionalParameters.ActivityNum = days;
        parameters.SortingParameters.OrderByActivityNumber = true;
        parameters.SortingParameters.SortType = SortType.Descending;

        var result = await endpoint.Dapp.GetDappsAsync(parameters);

        if (result?.Data is null || result.Data.Count == 0)
            return string.IsNullOrEmpty(search) ? "No dApps found." : $"No dApps found matching: {search}";

        var sb = new StringBuilder();
        sb.AppendLine($"## dApps (Page {page}, {result.ItemCount} total)");

        foreach (var dapp in result.Data)
        {
            sb.AppendLine($"---");
            sb.AppendLine($"- **{dapp.Name ?? "unnamed"}**");
            sb.AppendLine($"  ID: {dapp.Id}");
            sb.AppendLine($"  Transactions in the last {days} days: {dapp.ActivityNumber?.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) ?? "N/A"}");
            sb.AppendLine($"  Website: {dapp.WebsiteUrl ?? "N/A"}");
            sb.AppendLine($"  Description: {dapp.Description ?? "N/A"}");
        }

        sb.AppendLine($"---");
        sb.AppendLine($"Page {page} of {result.PageCount}");

        return sb.ToString();
    }

    [McpServerTool, Description("Get one Casper Network dApp by its ID (from GetDapps): description, website, owner and main contract package.")]
    public static async Task<string> GetDapp(
        CasperCloudRestClient client,
        CasperMcpOptions options,
        [Description("The dApp ID")] string dappId)
    {
        var endpoint = options.IsTestnet ? (INetworkEndpoint)client.Testnet : client.Mainnet;
        var dapp = await endpoint.Dapp.GetDappAsync(dappId, new()
        {
            PrimaryContractPackage = true,
            PrimaryContractOwnerPublicKey = true,
            PrimaryContractOwnerCsprName = true,
            PrimaryContractOwnerAccountInfo = true,
            PrimaryContractOwnerCentralizedAccountInfo = true
        });

        if (dapp is null)
            return $"dApp not found: {dappId}";

        var owner = NameHelpers.DisplayName(dapp.PrimaryContractOwnerAccountInfo, dapp.PrimaryContractOwnerCentralizedAccountInfo, dapp.PrimaryContractOwnerCsprName);
        var sb = new StringBuilder();
        sb.AppendLine($"## dApp: {dapp.Name ?? "unnamed"}");
        sb.AppendLine($"- **ID:** {dapp.Id}");
        sb.AppendLine($"- **Description:** {dapp.Description ?? "N/A"}");
        sb.AppendLine($"- **Website:** {dapp.WebsiteUrl ?? "N/A"}");
        sb.AppendLine($"- **Main Contract Package:** {NameHelpers.Labeled(dapp.PrimaryContractPackage?.Name, dapp.PrimaryContractPackageHash)}");
        sb.AppendLine($"- **Owner:** {NameHelpers.Labeled(owner, dapp.PrimaryContractOwnerPublicKey ?? dapp.PrimaryContractOwnerHash)}");
        sb.AppendLine($"- **Created:** {FormattingHelpers.FormatTimestamp(dapp.CreatedAt)}");

        return sb.ToString();
    }

    [McpServerTool, Description("Get the latest transactions that used a Casper Network dApp's contracts, newest first.")]
    public static async Task<string> GetDappTransactions(
        CasperCloudRestClient client,
        CasperMcpOptions options,
        [Description("The dApp ID (from GetDapps)")] string dappId,
        [Description("Page number (default: 1)")] int page = 1,
        [Description("Number of results per page (default: 10, max: 250)")] int pageSize = 10)
    {
        var endpoint = options.IsTestnet ? (INetworkEndpoint)client.Testnet : client.Mainnet;
        var result = await endpoint.Dapp.GetDappFeedTransactionsAsync(dappId, TransactionFeed.Request(page, pageSize));

        if (result?.Data is null || result.Data.Count == 0)
            return $"No transactions found for dApp: {dappId}";

        var sb = new StringBuilder();
        sb.AppendLine($"## dApp Transactions (Page {page}, {result.ItemCount} total)");
        TransactionFeed.AppendTo(sb, result.Data);

        sb.AppendLine($"---");
        sb.AppendLine($"Page {page} of {result.PageCount}");

        return sb.ToString();
    }
}
