using System.ComponentModel;
using System.Text;
using CasperMcp.Configuration;
using CasperMcp.Helpers;
using CSPR.Cloud.Net.Clients;
using CSPR.Cloud.Net.Parameters.Wrapper.CsprName;
using ModelContextProtocol.Server;

namespace CasperMcp.Tools;

[McpServerToolType]
public static class CsprNameTools
{
    [McpServerTool, Description("Resolve a CSPR.name to an account hash on the Casper Network.")]
    public static async Task<string> ResolveCsprName(
        CasperCloudRestClient client,
        CasperMcpOptions options,
        [Description("The CSPR.name to resolve (e.g., 'alice.cspr')")] string name)
    {
        var endpoint = options.IsTestnet ? (INetworkEndpoint)client.Testnet : client.Mainnet;
        var result = await endpoint.CsprName.GetCsprNameResolutionAsync(name);

        if (result is null)
            return $"CSPR.name not found: {name}";

        var sb = new StringBuilder();
        sb.AppendLine($"## CSPR.name Resolution");
        sb.AppendLine($"- **Name:** {result.Name ?? "N/A"}");
        sb.AppendLine($"- **Token ID:** {result.NameTokenId ?? "N/A"}");
        sb.AppendLine($"- **Resolved Hash:** {FormattingHelpers.FormatHash(result.ResolvedHash)}");
        sb.AppendLine($"- **Is Primary:** {(result.IsPrimary.HasValue ? FormattingHelpers.FormatBool(result.IsPrimary.Value) : "N/A")}");
        sb.AppendLine($"- **Expires At:** {result.ExpiresAt ?? "N/A"}");

        return sb.ToString();
    }

    [McpServerTool, Description("Get the CSPR.names that point to a Casper Network account. The reverse of ResolveCsprName.")]
    public static async Task<string> GetAccountCsprNames(
        CasperCloudRestClient client,
        CasperMcpOptions options,
        [Description("The public key or account hash")] string accountIdentifier,
        [Description("Page number (default: 1)")] int page = 1,
        [Description("Number of results per page (default: 10, max: 250)")] int pageSize = 10)
    {
        var endpoint = options.IsTestnet ? (INetworkEndpoint)client.Testnet : client.Mainnet;
        var result = await endpoint.CsprName.GetAccountCsprNameResolutionsAsync(accountIdentifier, new AccountCsprNameResolutionsRequestParameters
        {
            PageNumber = page,
            PageSize = Math.Min(pageSize, 250)
        });

        if (result?.Data is null || result.Data.Count == 0)
            return $"No CSPR.names found for account: {accountIdentifier}";

        var sb = new StringBuilder();
        sb.AppendLine($"## CSPR.names (Page {page}, {result.ItemCount} total)");

        foreach (var name in result.Data)
            sb.AppendLine($"- **{name.Name ?? "N/A"}** | Primary: {(name.IsPrimary.HasValue ? FormattingHelpers.FormatBool(name.IsPrimary.Value) : "N/A")} | Expires At: {name.ExpiresAt ?? "N/A"}");

        sb.AppendLine($"---");
        sb.AppendLine($"Page {page} of {result.PageCount}");

        return sb.ToString();
    }
}
