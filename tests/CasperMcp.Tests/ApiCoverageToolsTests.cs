using System.Net;
using System.Web;
using CasperMcp.Configuration;
using CasperMcp.Tools;
using CSPR.Cloud.Net.Clients;
using CSPR.Cloud.Net.Objects.Config;

namespace CasperMcp.Tests;

/// <summary>
/// Offline tests for the tools added in 3.5.0: what each one asks the API for, and what it prints.
/// The rows are trimmed copies of live responses. CSPR.cloud ignores what it does not recognise, so
/// a filter or sort that is not in the URL would go unnoticed at run time.
/// </summary>
public class ApiCoverageToolsTests
{
    private sealed class FakeApi(string body, HttpStatusCode status = HttpStatusCode.OK) : HttpMessageHandler
    {
        public Uri? Uri { get; private set; }
        public string Query(string name) => HttpUtility.ParseQueryString(Uri!.Query)[name] ?? "";

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Uri = request.RequestUri;
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) });
        }
    }

    private static FakeApi Page(params string[] rows) =>
        new($"{{\"item_count\":{rows.Length},\"page_count\":1,\"data\":[{string.Join(",", rows)}]}}");

    private static CasperCloudRestClient Client(FakeApi api) => new(new CasperCloudClientConfig("test-key"), new HttpClient(api));

    private static readonly CasperMcpOptions Options = new() { Network = "mainnet" };

    private const string Dapp = """
        {"activity_number":48205,"created_at":"2026-09-03T00:00:00Z","description":"Liquid staking","id":"dapp1","name":"Staked CSPR",
         "primary_contract_package_hash":"pkg1","primary_contract_owner_public_key":"01owner","primary_contract_owner_cspr_name":"owner.cspr","website_url":"https://example.com"}
        """;

    private const string Transaction = """
        {"deploy_hash":"tx1","block_height":9982718,"caller_public_key":"01caller","caller_cspr_name":"joer.cspr","status":"processed","cost":"2500000000",
         "error_message":"User error: 7","timestamp":"2026-12-21T07:00:00Z","contract_package_hash":"pkg1","contract_package":{"contract_package_hash":"pkg1","name":"CSPR.trade"},
         "contract_entrypoint":{"id":1,"name":"swap"},"transfers":[{"amount":"1000000000"},{"amount":"500000000"}]}
        """;

    [Fact]
    public async Task GetDapps_Ranks_By_Activity_And_Asks_For_The_Count_It_Sorts_By()
    {
        var api = Page(Dapp);

        var result = await DappTools.GetDapps(Client(api), Options, search: "staked", activityDays: 7);

        Assert.Equal("/dapps", api.Uri!.AbsolutePath);
        Assert.Equal("staked", api.Query("search"));
        Assert.Equal("activity_number", api.Query("order_by"));
        Assert.Equal("DESC", api.Query("order_direction"));
        // Without the count in includes, the API ignores the sort.
        Assert.Contains("activity_num(7)", api.Query("includes"));
        Assert.Contains("Staked CSPR", result);
        Assert.Contains("Transactions in the last 7 days: 48,205", result);
        Assert.Contains("dapp1", result);
    }

    [Fact]
    public async Task GetDapp_Shows_The_Owner_And_Main_Contract()
    {
        var api = new FakeApi($"{{\"data\":{Dapp}}}");

        var result = await DappTools.GetDapp(Client(api), Options, "dapp1");

        Assert.Equal("/dapps/dapp1", api.Uri!.AbsolutePath);
        Assert.Contains("owner.cspr (01owner)", result);
        Assert.Contains("pkg1", result);
        Assert.Contains("https://example.com", result);
    }

    [Fact]
    public async Task GetDapp_That_Does_Not_Exist_Is_Reported_As_Such()
    {
        var api = new FakeApi("{\"error\":{\"code\":\"not_found\",\"message\":\"not found\"}}", HttpStatusCode.NotFound);

        Assert.Equal("dApp not found: nope", await DappTools.GetDapp(Client(api), Options, "nope"));
    }

    [Fact]
    public async Task Transaction_Feeds_Say_What_Was_Called_And_What_Failed()
    {
        var dappApi = Page(Transaction);
        var accountApi = Page(Transaction);

        var dapp = await DappTools.GetDappTransactions(Client(dappApi), Options, "dapp1");
        var account = await AccountTools.GetAccountTransactions(Client(accountApi), Options, "01caller", page: 2, pageSize: 5);

        Assert.Equal("/dapps/dapp1/feed-transactions", dappApi.Uri!.AbsolutePath);
        Assert.Equal("/accounts/01caller/feed-transactions", accountApi.Uri!.AbsolutePath);
        Assert.Equal("2", accountApi.Query("page"));
        Assert.Equal("5", accountApi.Query("page_size"));
        foreach (var result in new[] { dapp, account })
        {
            Assert.Contains("joer.cspr (01caller)", result);
            Assert.Contains("CSPR.trade (pkg1)", result);
            Assert.Contains("swap", result);
            Assert.Contains("2 transfers, 1.500000000 CSPR", result);
            Assert.Contains("Failed: User error: 7", result);
        }
    }

    [Fact]
    public async Task GetAssociatedAccounts_Shows_The_Signing_Thresholds()
    {
        var api = Page("""{"account_hash":"hash1","public_key":"0203multi","balance":"210711609190606961","deployment_threshold":2,"key_management_threshold":3}""");

        var result = await AccountTools.GetAssociatedAccounts(Client(api), Options, "01signer");

        Assert.Equal("/accounts/01signer/associated-to-accounts", api.Uri!.AbsolutePath);
        Assert.Contains("0203multi", result);
        Assert.Contains("210,711,609.190606961 CSPR", result);
        Assert.Contains("Deployment Threshold: 2", result);
        Assert.Contains("Key Management Threshold: 3", result);
    }

    [Fact]
    public async Task GetAccountCsprNames_Lists_The_Names()
    {
        var api = Page("""{"name":"joer.cspr","is_primary":true,"expires_at":"2031-12-06T18:00:00Z","name_token_id":"1","resolved_hash":"hash1"}""");

        var result = await CsprNameTools.GetAccountCsprNames(Client(api), Options, "01caller");

        Assert.StartsWith("/accounts/01caller/", api.Uri!.AbsolutePath);
        Assert.Contains("joer.cspr", result);
        Assert.Contains("Primary: Yes", result);
        Assert.Contains("2031-12-06", result);
    }

    [Fact]
    public async Task Era_Rewards_Are_Filtered_Newest_First_And_Valued_In_Usd()
    {
        const string row = """{"amount":"17779254973474","era_id":25014,"rate":0.00142446,"timestamp":"2026-12-21T05:42:23Z"}""";
        var accountApi = Page(row);
        var purseApi = Page(row);

        var account = await AccountTools.GetAccountEraDelegationRewards(
            Client(accountApi), Options, "01caller", validatorPublicKey: "01validator", fromEraId: "25000", toEraId: "25014");
        var purse = await AccountTools.GetPurseEraDelegationRewards(Client(purseApi), Options, "uref-abc-007");

        Assert.Equal("/accounts/01caller/era-delegation-rewards", accountApi.Uri!.AbsolutePath);
        Assert.Equal("/purse-urefs/uref-abc-007/era-delegation-rewards", purseApi.Uri!.AbsolutePath);
        Assert.Contains("01validator", accountApi.Uri.Query);
        Assert.Contains("25000", accountApi.Uri.Query);
        Assert.Contains("25014", accountApi.Uri.Query);
        foreach (var api in new[] { accountApi, purseApi })
        {
            Assert.Equal("era_id", api.Query("order_by"));
            Assert.Equal("DESC", api.Query("order_direction"));
        }
        foreach (var result in new[] { account, purse })
        {
            Assert.Contains("Era 25014", result);
            Assert.Contains("17,779.254973474 CSPR", result);
            // 17,779.254973474 * 0.00142446
            Assert.Contains("$25.33", result);
        }
    }

    [Fact]
    public async Task GetFtDailyVolumes_Sends_The_Currency_And_The_Dates()
    {
        var api = Page("""{"date":"2026-12-21T00:00:00Z","currency_id":1,"dex_ids":[1],"token_contract_package_hash":"pkg1","volume":"52.491066433752969074279935239925","token_volume":"36840.911316913000000000"}""");

        var result = await FtRateTools.GetFtDailyVolumes(
            Client(api), Options, "pkg1", fromDate: new DateTime(2026, 12, 1), toDate: new DateTime(2026, 12, 21));

        Assert.Equal("/ft/pkg1/daily-volumes", api.Uri!.AbsolutePath);
        Assert.Equal("1", api.Query("currency_id"));
        // The API silently ignores a date without a time zone.
        Assert.StartsWith("2026-12-01T00:00:00", api.Query("from"));
        Assert.EndsWith("Z", api.Query("from"));
        // This endpoint leaves the end date out, so midnight would lose the last day that was asked for.
        Assert.StartsWith("2026-12-21T23:59:59", api.Query("to"));
        Assert.Equal("date", api.Query("order_by"));
        Assert.Contains("2026-12-21", result);
        Assert.Contains("52.49", result);
        Assert.Contains("36,840.91", result);
    }

    [Fact]
    public async Task GetPair24hVolumes_Asks_For_The_Pair_In_The_Currency()
    {
        var api = Page("""{"contract_package_hash":"pair1","token0_contract_package_hash":"t0","token1_contract_package_hash":"t1","volume":"166.101636315410640000","currency_id":1,"dex_ids":[1],"token0_volume":"117467.248974024000000000","token1_volume":"107648.662992518000000000","timestamp":"2026-12-21T07:15:50Z"}""");

        var result = await DexTools.GetPair24hVolumes(Client(api), Options, "pair1");

        Assert.Equal("/pair-24h-volumes", api.Uri!.AbsolutePath);
        Assert.Equal("pair1", api.Query("contract_package_hash"));
        Assert.Equal("1", api.Query("currency_id"));
        Assert.Contains("166.10", result);
        Assert.Contains("117,467.25", result);
        Assert.Contains("107,648.66", result);
    }

    [Fact]
    public async Task GetSwaps_Prints_The_Pair_That_GetPair24hVolumes_Needs()
    {
        var api = Page("""{"transaction_hash":"tx1","pair_contract_package_hash":"pair1","dex_id":1}""");

        Assert.Contains("Pair: pair1", await DexTools.GetSwaps(Client(api), Options));
    }

    [Fact]
    public async Task GetDailyCurrencyRates_Returns_The_Newest_Day_First()
    {
        var api = Page("""{"currency_id":1,"amount":0.00262975,"created":"2026-08-31T00:00:00Z"}""");

        var result = await CurrencyTools.GetDailyCurrencyRates(Client(api), Options, "1", fromDate: new DateTime(2026, 8, 1), toDate: new DateTime(2026, 8, 31));

        Assert.Equal("/currencies/1/daily-rates", api.Uri!.AbsolutePath);
        Assert.Equal("DESC", api.Query("order_direction"));
        Assert.EndsWith("Z", api.Query("from"));
        Assert.StartsWith("2026-08-31T23:59:59", api.Query("to"));
        Assert.Contains("2026-08-31: 0.00262975", result);
    }

    [Fact]
    public async Task GetNodeStatus_Shows_The_Version_And_The_Last_Block()
    {
        var api = new FakeApi("""{"data":{"build_version":"2.2.4-37153d5","last_progress":"2026-12-21T07:22:10Z","last_added_block":{"height":9982764,"timestamp":"2026-12-21T07:22:09Z","era_id":25015,"current_gas_price":1},"last_switch_block":{"timestamp":"2026-12-21T05:42:23Z"}}}""");

        var result = await NetworkTools.GetNodeStatus(Client(api), Options);

        Assert.Contains("2.2.4-37153d5", result);
        Assert.Contains("9,982,764", result);
        Assert.Contains("25015", result);
        Assert.Contains("2026-12-21 05:42:23 UTC", result);
    }
}
