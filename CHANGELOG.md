# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [3.5.0] - 2026-12-21

### Added

Twelve read tools for what CSPR.cloud API 2.15.0 added, each run against the live API:

- **dApps:** `GetDapps` lists them by recent activity and searches by name, `GetDapp` shows one with
  its owner and main contract, and `GetDappTransactions` shows what its users are doing.
- **Accounts:** `GetAccountTransactions` lists every transaction that involves an account, where
  `GetAccountDeploys` only has the ones it sent. `GetAssociatedAccounts` finds the multisig accounts a
  key can sign for. `GetAccountCsprNames` is the reverse of `ResolveCsprName`.
- **Staking income:** `GetAccountEraDelegationRewards` and `GetPurseEraDelegationRewards` give the
  reward of each era with its USD value at the time, for one validator or a range of eras.
- **Trading:** `GetFtDailyVolumes` gives a token's DEX volume per day, and `GetPair24hVolumes` what a
  pair traded in the last 24 hours.
- **`GetDailyCurrencyRates`** gives one CSPR rate per day, for a price trend or the price on a date.
- **`GetNodeStatus`** gives the node version, the last block and when the era began.

`toDate` includes that day in both date-range tools. CSPR.cloud includes it for rates and leaves it
out for volumes, so the tools ask up to the last second of the day.

`GetSwaps` now prints each swap's pair, which `GetPair24hVolumes` needs.

### Fixed

- **`GetContractEntryPoints` listed at most 10 entry points.** The API returns 10 rows unless asked
  for more, and the tool never asked, so a contract with 35 functions was headed `35 total` above a
  list of 10, with nothing to say the rest were missing. It now asks for 250, and takes `page` and
  `pageSize` like the other list tools.
- **`GetCentralizedAccounts` ignored `page` and `pageSize`.** Every call returned the first 10
  accounts, and page 2 printed those same 10 under the heading `Page 2`. CSPR.Cloud.Net 4.3.0
  accepted the paging and never sent it; fixed upstream in 4.4.0.
- **`CreateAwaitingDeploy` and `GetAwaitingDeploy` use the format CSPR.cloud documents.** The deploy
  is sent in a `deploy` property, and the stored deploy is read from the documented response. Also
  fixed upstream in 4.4.0. These endpoints need a CSPR.cloud plan that includes them, so this follows
  the documentation and has not been run against the live API.

### Changed

- Upgraded CSPR.Cloud.Net 4.3.0 → 4.4.0, which covers CSPR.cloud API 2.15.0. No tool was
  removed or renamed.

## [3.4.0] - 2026-11-12

### Fixed

- **`GetSupplyInfo` printed the CSPR supply a billion times too small.** CSPR.cloud's `/supply`
  reports `total` and `circulating` in whole CSPR (its documented example is `13549811451`, a
  13.5-billion-CSPR supply), but the tool ran both through the motes-to-CSPR conversion and divided
  them by 10^9 again: the live mainnet total of 20,182,293,198 CSPR printed as `20.182293250 CSPR`.
  An agent relaying that told a user the circulating supply was "17.27 CSPR out of 19.97 CSPR". Both
  figures now print as whole CSPR (`20,182,293,198 CSPR`).

### Added

- **`GetNetworkActivity` (`get_network_activity`) counts the last 1 to 24 hours of the network.**
  CSPR.cloud has no statistics endpoint, so "how many transactions a day?", "how many native
  transfers?" or "how much was paid in fees today?" had no tool. Parameter `hours` (1–24, default
  24), counted back from the latest block. It reports the window (heights, block count, times),
  the average block time, transactions with their categories (native transfers, auction,
  install/upgrade, small, medium, large), CSPR.cloud's contract-call count (which overlaps those
  categories, so it is never added to the total), failed transactions, fees paid (cost minus refund)
  and distinct senders.

  `/blocks` ignores height and time filters, so the tool pages it newest-first, four pages at a time,
  and sums each block's counters; `/deploys` is paged for the same blocks' failures, fees and senders,
  stopping once transaction times pass the window by mainnet's 2-hour `max_ttl`. Over 1,000 mainnet
  blocks the categories summed to exactly `/deploys`' count for the same heights, and a one-hour
  window matched a direct API count to the mote. A 24-hour window reads about 53 pages in about
  4 seconds. Blocks that land during the read are de-duplicated; a higher page served before a lower
  one can skip blocks, and repair rounds re-read whichever pages now hold them. Rate-limited pages are
  retried with backoff, and the output says when a read hit its page limit or a block could not be read.

- **`GetValidators` sums the delegators when one page holds every validator.** "How many delegators
  are on Casper?" left an agent adding up 69 numbers. With a page size that covers the era's whole set,
  the tool now prints `Delegators summed over all 69 validators: 16,773`, noting that an account
  delegating to several validators is counted once for each. A partial page prints no sum, so it is
  never read as the network's total. No extra request.

## [3.3.1] - 2026-09-19

### Fixed

- **Upgraded CSPR.Cloud.Net 3.0.0 → 4.3.0, which fixes two more silently-wrong fields.**
  `GetAccountUndelegations` rendered `Era of Creation: N/A` for every withdrawal, and its
  `Delegator Type` line read `Account` on every row regardless of the truth — both because the SDK
  bound those properties to JSON keys the API never emits (`era_of_creation` and
  `delegator_identifier_type_id`; the wire names are `era_id` and `withdrawal_type_id`). The type id
  is non-nullable, so it read 0 — which means "public key" — and a purse withdrawal was reported as
  an account withdrawal with no way for a caller to tell. Fixed upstream in CSPR.Cloud.Net 4.3.0.
- **Removed the v3.3.0 workaround for the average-performance score.** That release routed
  `GetHistoricalValidatorAveragePerformance` through the plural endpoint because
  `ValidatorPerformanceData.AverageScore` was bound to `average_score` while the API emits `score`.
  CSPR.Cloud.Net 4.3.0 binds it correctly, so the tool calls the singular endpoint it was always
  meant to use.

### Changed

- `FormattingHelpers` gained `decimal?` overloads of `FormatPercentage` and `FormatDouble`.
  CSPR.Cloud.Net 4.0.0 retyped every rate, fee and share from `float?`/`double?` to `decimal?` —
  money should not round-trip through binary floating point — and the tools now bind to those.

## [3.3.0] - 2026-09-19

### Fixed

- **Tools now request the optional data they print.** CSPR.cloud omits
  [optional properties](https://docs.cspr.cloud/documentation/overview/optional-properties) unless a
  request asks for them with `includes`; the SDK exposes this as the `OptionalParameters` flags on a
  request-parameters object, all defaulting to `false`. No tool in this server had ever set one, so
  every field that depends on optional data rendered `N/A` — indistinguishable from a genuine zero —
  and every entity printed as a bare hash. 44 occurrences across 18 tool files, each confirmed
  against the live API before fixing. The worst three:

  - **`GetAccountBalance` understated totals by the entire staked and delegated position.** Both
    components printed `N/A` and the line labelled *"Total (liquid + staked + delegated)"* silently
    equalled the liquid balance alone. One mainnet account holding **904,257,784 CSPR delegated**
    was reported as a total of **109.36 CSPR**.
  - **`GetAccountInfo` reported no staking for accounts that were staking.** Staked, delegated,
    undelegating and auction status were all `N/A`; an active validator with 57,794 CSPR staked
    showed as having none.
  - **`GetDeploy` could never render its transfers.** The whole `### Transfers (N)` section was
    unreachable because `DeployOptionalParameters.Transfers` was never set.

- **Validators, accounts and every other named entity now show their name.** Account-info names
  (`account_info.info.owner.name`), CSPR.cloud's curated names and CSPR.names are requested and
  rendered next to the key — so a client can answer *"what is Era Guardian's commission?"* instead
  of matching hex by hand. The key is always kept alongside the name: the name is a convenience,
  the key is the identity. Affects validators, bidders, delegators, block proposers, deploy callers,
  transfer counterparties, contract packages, token holders and NFT owners.

- **`GetHistoricalValidatorAveragePerformance` printed `Average Score: N/A` for every era.** Not an
  `includes` bug: the SDK binds `ValidatorPerformanceData.AverageScore` to JSON `average_score`
  while the endpoint emits `score`, so the value never deserialized. Routed through the plural
  endpoint, whose model binds `score` correctly. For one validator that is 12,733 eras of blank
  output now showing the real figure.

- **Removed a phantom field.** `GetAccountInfo` printed an *"Undelegated Balance"* line for a
  property the API does not return under any `includes` combination, so it was `N/A` permanently.
  (*"Undelegating Balance"*, a real field, remains and now populates.)

### Added

- `NameHelpers` — one place that resolves a display name from account info, the centralized record
  or a CSPR.name, and labels a hash with it. Account-info names are self-declared and neither
  unique nor verified, so they are always shown beside the key, never instead of it.
- Integration tests covering the regression: the staked balance a tool prints must be the one the
  API holds, and a named validator must render its name.

## [3.2.1] - Superseded by 3.3.0

### Added
- **Official MCP registry listing.** `server.json` describes the `ghcr.io/msanlisavas/casper-mcp`
  image for registry.modelcontextprotocol.io, and the image now carries the
  `io.modelcontextprotocol.server.name` label the registry verifies it by.

### Fixed
- **README install instructions.** The Quick Start no longer offers `dotnet tool install -g CasperMcp`:
  the package is not published on NuGet, so that command failed. Docker now comes first, and the
  global tool is packed from source with `dotnet pack -o nupkg`. That also fixes "Pack as global
  tool", whose `src/CasperMcp/nupkg` folder never received the package (`dotnet pack` writes to
  `bin/Release` unless given `-o`).

## [3.2.0] - 2026-07-06

### Added
- **`GetNft` now returns token metadata.** The single-token detail response includes onchain and
  offchain NFT metadata, rendered as indented JSON in fenced code blocks (each section is omitted
  when the token carries no metadata of that kind).

## [3.1.0] - 2026-06-05

### Added
- **Local autonomous signer (stdio-only).** Five new write tools — `BuildTransferTransaction`,
  `BuildDelegateTransaction`, `BuildUndelegateTransaction`, `BuildRedelegateTransaction`,
  `SignAndSubmitTransaction` — for native CSPR transfers and staking, built on `Casper.Network.SDK`
  3.2.0 (`TransactionV1` / `account_put_transaction`).
- **Local fail-closed policy engine:** recipient/validator allowlists; **separate transfer caps
  (per-tx + daily) and an independent stake per-tx cap** so staking large amounts never loosens the
  transfer guardrail; undelegate is uncapped (returns your own funds); delegate/redelegate gate the
  validator that *receives* the stake; testnet-default with explicit mainnet opt-in; sender check;
  byte-level validation; append-only audit log + spend ledger.
- `--enable-writes`, `--key-path`, `--key-algo`, `--policy-path`, `--node-rpc-url` flags (+ env).
- Self-contained single-file release binaries (win-x64 / osx-arm64 / linux-x64).

### Changed
- The missing `X-CSPR-Cloud-Api-Key` error now links the CSPR.cloud setup docs
  (https://docs.cspr.cloud/agentic-tools/mcp-server) so an agent can walk the user through configuring
  and restarting their MCP client.

### Security
- Writes are **stdio-only**; the remote HTTP surface stays strictly read-only (enforced by
  registration + a regression test). The private key never leaves the local process and its
  signature is never returned to the agent. See the README threat model for mainnet guidance.
- Node submission errors (e.g. a sub-minimum transfer amount, insufficient balance) are surfaced as
  graceful, audited messages carrying the node's reason — a rejected submit never crashes the signer
  and never debits the spend ledger. Verified end-to-end on live testnet.

## [3.0.1] - 2026-06-02

### Fixed

- **Pre-dispatch rejections on `/mcp` are now valid JSON-RPC 2.0 errors.** When a request to the MCP endpoint is rejected before tool dispatch — missing `X-CSPR-Cloud-Api-Key`, invalid `X-Casper-Network`, or a failed `apikey`-mode shared secret — the server now returns a JSON-RPC error envelope (`{"jsonrpc":"2.0","error":{"code","message"},"id"}`) instead of a bare `{"error":"..."}` body. MCP clients (e.g. Codex/`rmcp`) deserialize the response body as a JSON-RPC message regardless of HTTP status, so the old shape produced an opaque "did not match any variant of `JsonRpcMessage`" error instead of the real reason; the envelope lets clients surface the actual message. HTTP status is unchanged (missing key → `401`, invalid network → `400`) and the request `id` is echoed back when present. The missing-key message is now self-explanatory for agents — it names the `CSPR_CLOUD_API_KEY` environment variable, the `X-CSPR-Cloud-Api-Key` header it maps to, and that the client must be restarted — so an assistant can walk the user through their local MCP-client config (e.g. a Codex `env_http_headers = { "X-CSPR-Cloud-Api-Key" = "CSPR_CLOUD_API_KEY" }` entry in `~/.codex/config.toml`). Non-`/mcp` paths and the `/health`·`/ready`·`/.well-known` probes keep their existing plain shape. The framework-emitted JWT `401` (`--auth-mode jwt`) is unchanged.

## [3.0.0] - 2026-05-26

### Added

- **Multi-tenant remote profile**: stateless Streamable HTTP transport at `/mcp` (path configurable via `--mcp-path`). Each request must carry `X-CSPR-Cloud-Api-Key: <key>` — there is no global startup CSPR key in http mode. Optional `X-Casper-Network: mainnet|testnet` header overrides the server default per request.
- **Pluggable auth** via `--auth-mode` / `CASPER_MCP_AUTH_MODE`:
  - `none` (default) — no built-in auth; trust a fronting WAF/proxy.
  - `apikey` — shared secret via `Authorization: Bearer <secret>` or `X-API-Key`; configured with `--auth-api-key` / `CASPER_MCP_AUTH_API_KEY`.
  - `jwt` — OAuth 2.1 resource server: validates `Authorization: Bearer <JWT>` against `--auth-jwt-authority` / `CASPER_MCP_AUTH_JWT_AUTHORITY` and `--auth-jwt-audience` / `CASPER_MCP_AUTH_JWT_AUDIENCE`; serves OAuth 2.0 protected-resource metadata at `/.well-known/oauth-protected-resource`.
- **Readiness endpoint**: `GET /ready` (joins `/health` as an unauthenticated probe).
- Pooled HTTP connections via `IHttpClientFactory` with central typed error mapping.
- `--mcp-path` flag to customize the MCP endpoint path (default `/mcp`).
- **Observability**: opt-in OpenTelemetry (traces + metrics) enabled by setting `OTEL_EXPORTER_OTLP_ENDPOINT`. Captures ASP.NET Core, outbound HttpClient, .NET runtime, and custom `casper-mcp` tool instrumentation — `casper_mcp.tool.calls` (counter) and `casper_mcp.tool.duration` (histogram), tagged by `tool` and `status`. Plus structured JSON logs (one line per tool call: `tool`, `status`, `duration_ms`, `tenant`, `correlation_id`). Traffic is tagged with a **non-reversible fingerprint** of the CSPR.Cloud key, so per-agent activity is correlatable across logs/metrics/traces without exposing the key.
- **Environment-variable configuration**: `CASPER_MCP_TRANSPORT`, `CASPER_MCP_PORT`, `CASPER_MCP_NETWORK`, `CASPER_MCP_PATH` (container-friendly; CLI args still override).

### Removed (BREAKING)

- **`/sse` endpoint removed** — use `/mcp` (Streamable HTTP, stateless).
- **`--transport sse` removed** — use `--transport http`.
- **`--server-api-key` / `CASPER_MCP_SERVER_API_KEY` removed** — use `--auth-mode apikey` with `--auth-api-key` / `CASPER_MCP_AUTH_API_KEY`.
- **10 `Watch*` WebSocket streaming tools removed**: `WatchBlocks`, `WatchDeploys`, `WatchTransfers`, `WatchAccountBalances`, `WatchContracts`, `WatchContractPackages`, `WatchContractEvents`, `WatchFtTokenActions`, `WatchNfts`, `WatchNftActions`. Poll request/response tools instead (e.g. repeated `GetDeploy` for transaction confirmation).
- Per-request CSPR.Cloud key is now required in http mode (missing `X-CSPR-Cloud-Api-Key` → HTTP 401).
- Tool count: 92 → 82 (removed 10 Watch* tools).

### Changed

- Upgraded `CSPR.Cloud.Net` dependency to **3.0.0**, which standardizes upstream response handling: `404 Not Found` now returns `null` (surfaced as a clean "not found" tool result) instead of throwing, `429` maps to a rate-limit error, and all `5xx` map to a server error.
- Upstream errors are now mapped centrally to clear, safe messages (authentication failed / invalid parameters / rate limited / temporarily unavailable). Raw exception text, stack traces, and secrets are never returned to the agent or written to logs.

### Fixed

- **Centralized-accounts tools now work** (`get_centralized_accounts`, `get_centralized_account_info`) — previously returned `404` due to a wrong upstream path in the SDK (fixed in `CSPR.Cloud.Net` 3.0.0).
- **Bidder tools** (`get_bidders`, `get_bidder`) now send the required `era_id`, defaulting to the current era — previously failed with `400 Empty era_id`.
- **FT rate tools** (`get_ft_rates`, `get_ft_daily_rates`, and the `*_rate_latest` variants) now send the required `currency_id` (default USD) — previously failed with `400 Empty currency_id`.
- **FT DEX rate tools** (`get_ft_dex_rate_latest`, `get_ft_dex_rates`, `get_ft_daily_dex_rate_latest`, `get_ft_daily_dex_rates`) now take a required `targetContractPackageHash` (the API mandates a target token) — previously failed with `400`.
- **Block list views** (`get_latest_blocks`, `get_validator_blocks`) now emit the full block hash so an agent can chain it into `get_block` / `get_block_deploys` — previously truncated to 16 characters.
- **Tools no longer swallow exceptions** — a central `ToolInvocationFilter` owns error handling: failures return an MCP `IsError` result, are logged once with a correlation id, and `OperationCanceledException` propagates so a client/WAF disconnect cancels in-flight work.
- **429 Too Many Requests** is now surfaced as a clear "rate limited, retry shortly" message instead of a generic error.
- **OAuth discovery** (`GET /.well-known/oauth-protected-resource`) is no longer rejected by the per-agent-key requirement in `jwt` mode.
- **Upstream timeout**: the CSPR.Cloud HTTP client now has a 30s timeout so a hung upstream cannot hold a request past typical WAF/proxy idle limits.
- **Log redaction**: the SDK client is no longer handed the app logger (its exception text can include raw upstream bodies); only the redacted tenant fingerprint is ever logged.

## [2.9.0] - 2026-05-07

Version jumps directly from `1.2.0` to `2.9.0` to align with `CSPR.Cloud.Net` SDK and the CSPR Cloud API revision the MCP wraps. Going forward, the MCP version tracks the SDK + API version so consumers can see at a glance which API revision a given MCP build covers.

### Added

- **Streaming Tools** (10 new): `WatchBlocks`, `WatchDeploys`, `WatchTransfers`, `WatchAccountBalances`, `WatchContracts`, `WatchContractPackages`, `WatchContractEvents`, `WatchFtTokenActions`, `WatchNfts`, `WatchNftActions` — subscribe to CSPR.Cloud Streaming API and capture up to N events or timeout. Each tool exposes `maxEvents` (1-50) and `timeoutSeconds` (1-120), plus stream-specific filters.
- **Account Tools**: `GetAccountUndelegations` — pending undelegations (released 7 eras after creation).
- **NFT Tools**: `GetNetworkNfts` — paginated network-wide NFT list with optional contract-package, owner, and block-height filters.
- New `CasperCloudSocketClient` registered in DI for streaming.
- `FormattingHelpers.SumMotes` (BigInteger-safe summation), `FormatUnixSeconds`, `FormatPercentage(string?)` overload, and `MotesToCspr(string?)` upgraded to BigInteger to support uint64-overflow-safe motes from SDK 2.x.
- `GetAccountInfo` now surfaces `UndelegatingBalance` and `CSPR.name` when present.
- `GetDeploy` now surfaces `CallerHash`, `CallerCsprName`, `ConsumedGas`, `RefundAmount`, and Casper 2.0 `VersionId`.
- `GetFtTokenInfo` now surfaces `IconUrl` and `WebsiteUrl` for the contract package.
- `GetSupplyInfo` now surfaces `TotalAnnualIssuance`, `AnnualStakingRewardsIssuance`, `AnnualEcosystemSustainIssuance`.

### Changed

- Upgraded `CSPR.Cloud.Net` NuGet package from `1.1.0` to `2.9.0` (SDK version now tracks the CSPR Cloud API version it covers).
- All monetary fields in SDK responses now flow through `BigInteger`-based formatting to handle uint64 overflow (was: `ulong?`).
- Supply timestamp now correctly parsed as Unix seconds (was: ISO timestamp).
- Validator percentage fields (Fee, SelfShare, NetworkShare) now formatted from `string` (SDK type changed in v2.4.3+).
- Tool count: 80 → 92 (added 10 streaming snapshot tools + 2 new REST tools).

## [1.2.0] - 2026-02-25

### Added

- **DEX Tools**: `GetDexes`, `GetSwaps` — query decentralized exchanges and token swaps
- **FT Rate Tools**: `GetFtRateLatest`, `GetFtRates`, `GetFtDailyRateLatest`, `GetFtDailyRates`, `GetFtDexRateLatest`, `GetFtDexRates`, `GetFtDailyDexRateLatest`, `GetFtDailyDexRates` — fungible token price/rate data (fiat and token-to-token)
- **CSPR.name Tools**: `ResolveCsprName` — resolve CSPR.name to account hash
- **Awaiting Deploy Tools**: `GetAwaitingDeploy`, `CreateAwaitingDeploy`, `AddAwaitingDeployApproval` — multi-signature deploy workflow
- **Token Tools**: `GetFtActionTypes` — list of fungible token action types
- **Transfer Tools**: `GetPurseTransfers` — transfers by purse URef
- **Account Tools**: `GetPurseDelegations`, `GetPurseDelegationRewards`, `GetTotalPurseDelegationRewards` — purse-based delegation queries
- **Validator Tools**: `GetValidatorEraRewards` — validator rewards aggregated by era
- Integration tests for all 20 new tools (108 tests total)

### Changed

- Upgraded `CSPR.Cloud.Net` NuGet package from `1.0.11` to `1.1.0`
- Updated README with full tool documentation (80 tools across 16 categories)
- Updated `mcp.json` manifest with all tool names

## [1.1.0] - 2025-02-25

### Added

- **Bidder Tools**: `GetBidder`, `GetBidders` — query bidder data on the Casper Network
- **Currency Tools**: `GetCurrentCurrencyRate`, `GetHistoricalCurrencyRates`, `GetCurrencies` — CSPR exchange rate data
- **Centralized Account Tools**: `GetCentralizedAccountInfo`, `GetCentralizedAccounts` — centralized account metadata
- **Account Tools**: `GetAccounts`, `GetAccountContractPackages`, `GetAccountDelegationRewards`, `GetTotalAccountDelegationRewards`, `GetTotalValidatorDelegatorRewards`
- **Block Tools**: `GetValidatorBlocks` — blocks proposed by a validator
- **Contract Tools**: `GetContracts`, `GetContractTypes`, `GetContractEntryPointCosts`, `GetContractPackages`, `GetContractsByContractPackage`
- **Deploy Tools**: `GetDeploys`, `GetBlockDeploys`, `GetDeployExecutionTypes`
- **Transfer Tools**: `GetDeployTransfers` — transfers within a specific deploy
- **Validator Tools**: `GetValidatorDelegations`, `GetValidatorRewards`, `GetValidatorTotalRewards`, `GetHistoricalValidatorPerformance`, `GetHistoricalValidatorAveragePerformance`, `GetHistoricalValidatorsAveragePerformance`
- **Token Tools**: `GetFungibleTokenActions`, `GetAccountFungibleTokenActions`, `GetContractPackageFungibleTokenActions`
- **NFT Tools**: `GetNft`, `GetNftStandards`, `GetNftMetadataStatuses`, `GetNftActionsForToken`, `GetAccountNftActions`, `GetContractPackageNftActions`, `GetNftActionTypes`, `GetContractPackageNftOwnership`, `GetAccountNftOwnership`
- `FormatDouble` and `FormatDecimal` helpers for performance scores and cost formatting
- Integration tests for all 60 tools (90 tests total)

### Changed

- Updated README with full tool documentation (60 tools across 12 categories)
- Updated `mcp.json` manifest with all tool names

## [1.0.0] - 2025-02-24

### Added

- Initial release with 20 MCP tools
- Account, Block, Deploy, Validator, Contract, Token, NFT, Transfer, and Network tools
- stdio and SSE/HTTP transport support
- Docker support with GitHub Container Registry publishing
- API key authentication middleware for SSE mode
- Integration tests against CSPR.Cloud testnet
