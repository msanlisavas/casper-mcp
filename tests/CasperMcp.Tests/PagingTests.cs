using System.Net;
using System.Web;
using CasperMcp.Configuration;
using CasperMcp.Tools;
using CSPR.Cloud.Net.Clients;
using CSPR.Cloud.Net.Objects.Config;

namespace CasperMcp.Tests;

/// <summary>
/// Offline checks that a tool's paging reaches the API. The fake answers the way CSPR.cloud does:
/// without <c>page_size</c> it returns 10 rows, whatever <c>item_count</c> says.
/// </summary>
public class PagingTests
{
    private sealed class PagedApi(int rows, Func<int, string> row) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var query = HttpUtility.ParseQueryString(request.RequestUri!.Query);
            var page = int.Parse(query["page"] ?? "1");
            var size = int.Parse(query["page_size"] ?? "10");
            var data = Enumerable.Range(1, rows).Skip((page - 1) * size).Take(size).Select(row);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    $"{{\"item_count\":{rows},\"page_count\":{(rows + size - 1) / size},\"data\":[{string.Join(",", data)}]}}")
            });
        }
    }

    private static CasperCloudRestClient Client(int rows, Func<int, string> row) =>
        new(new CasperCloudClientConfig("test-key"), new HttpClient(new PagedApi(rows, row)));

    private static readonly CasperMcpOptions Options = new() { Network = "mainnet" };

    private static string EntryPoint(int i) => $"{{\"id\":{i},\"contract_hash\":\"c\",\"name\":\"entry_{i:000}\"}}";

    private static string CentralizedAccount(int i) => $"{{\"account_hash\":\"hash{i:000}\",\"name\":\"account_{i:000}\"}}";

    [Fact]
    public async Task GetContractEntryPoints_Lists_Every_Entry_Point_By_Default()
    {
        var result = await ContractTools.GetContractEntryPoints(Client(35, EntryPoint), Options, "c");

        Assert.Contains("35 total", result);
        Assert.All(Enumerable.Range(1, 35), i => Assert.Contains($"entry_{i:000}", result));
    }

    [Fact]
    public async Task GetCentralizedAccounts_Returns_The_Requested_Page()
    {
        var result = await CentralizedAccountTools.GetCentralizedAccounts(Client(35, CentralizedAccount), Options, page: 2, pageSize: 20);

        Assert.DoesNotContain("account_020", result);
        Assert.Contains("account_021", result);
        Assert.Contains("account_035", result);
        Assert.Contains("Page 2 of 2", result);
    }
}
