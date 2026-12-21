using System.Text;
using CSPR.Cloud.Net.Objects.Deploy;
using CSPR.Cloud.Net.Parameters.OptionalParameters.Deploy;
using CSPR.Cloud.Net.Parameters.Wrapper.Deploy;

namespace CasperMcp.Helpers;

/// <summary>What the account and dApp transaction feeds ask for and how a row reads.</summary>
internal static class TransactionFeed
{
    public static FeedTransactionsRequestParameters Request(int page, int pageSize) => new()
    {
        PageNumber = page,
        PageSize = Math.Min(pageSize, 250),
        // All optional: without them a row is hashes only, with no contract, function or amount.
        OptionalParameters = new DeployOptionalParameters
        {
            AccountInfo = true,
            CentralizedAccountInfo = true,
            CallerCsprName = true,
            ContractPackage = true,
            ContractEntrypoint = true,
            Transfers = true
        }
    };

    public static void AppendTo(StringBuilder sb, IEnumerable<DeployData> transactions)
    {
        foreach (var tx in transactions)
        {
            sb.AppendLine($"---");
            sb.AppendLine($"- **Transaction:** {FormattingHelpers.FormatHash(tx.DeployHash)}");
            sb.AppendLine($"  Caller: {NameHelpers.Labeled(NameHelpers.DisplayName(tx.AccountInfo, tx.CentralizedAccountInfo, tx.CallerCsprName), tx.CallerPublicKey ?? tx.CallerHash)}");
            if (!string.IsNullOrEmpty(tx.ContractPackageHash))
                sb.AppendLine($"  Contract: {NameHelpers.Labeled(tx.ContractPackage?.Name, tx.ContractPackageHash)} | Entry Point: {tx.ContractEntrypoint?.Name ?? "N/A"}");
            if (tx.Transfers is { Count: > 0 } transfers)
                sb.AppendLine($"  Moved: {transfers.Count} transfer{(transfers.Count == 1 ? "" : "s")}, {FormattingHelpers.MotesToCspr(FormattingHelpers.SumMotes(transfers.Select(t => t.Amount).ToArray()))}");
            sb.AppendLine($"  {(string.IsNullOrEmpty(tx.ErrorMessage) ? $"Status: {tx.Status ?? "N/A"}" : $"Failed: {tx.ErrorMessage}")} | Cost: {FormattingHelpers.MotesToCspr(tx.Cost)}");
            sb.AppendLine($"  Block: {tx.BlockHeight?.ToString() ?? "N/A"} | {FormattingHelpers.FormatTimestamp(tx.Timestamp)}");
        }
    }
}
