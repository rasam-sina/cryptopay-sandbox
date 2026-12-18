# CryptoPay Sandbox

Watch an invoice move from partial payment to settlement. A local ASP.NET Core endpoint folds repeated transfer observations into a single balance and signs a sample webhook for each snapshot.

![An invoice for 120 DEMO with 75 settled and 45 awaiting a second confirmation](docs/demo.png)

[Mobile preview](docs/mobile.png) · [C# source](src/) · [Tests](tests/) · [CI workflow](.github/workflows/test.yml)

## Run locally

Install the **.NET 10 SDK**. The browser UI uses plain HTML, CSS and JavaScript. No database, credentials or separate frontend build is required.

```sh
git clone https://github.com/rasam-sina/cryptopay-sandbox.git
cd cryptopay-sandbox
dotnet run --project src -- --urls http://127.0.0.1:5210
```

Open [the local demo](http://127.0.0.1:5210) in your browser. The app keeps no saved sessions.

## Try it

Start with invoice **INV-2048**. The first transfer has cleared the two-confirmation threshold. The second still needs one observation.

1. Choose **Replay last**. The merged count increases while settled funds stay at 75.
2. Choose **Next event**. The remaining 45 settles and the state changes to **Paid**.
3. Raise the threshold to three and step through the remaining updates. The final extra transfer produces **Overpaid**.

## How it works

[Invoice.cs](src/Invoice.cs) groups observations by transfer ID. It keeps the highest confirmation count for each ID and rejects conflicting amounts. The invoice uses decimal amounts with two fractional digits.

| Condition, evaluated in order | State |
| --- | --- |
| Settled above target | Overpaid |
| Settled at target | Paid |
| Expiry flag set while short | Expired |
| Unconfirmed value remains | Confirming |
| Some funds settled | Partial |
| No observations | Awaiting |

[POST /preview](src/Program.cs) returns the summary, the exact serialized body, a hexadecimal HMAC-SHA256 signature and the verification result. A new random signing key lives in memory for the process lifetime. The signature covers the raw body before display formatting.

The tests cover replay ordering, conflicting IDs, rounding boundaries, expiry and payload tampering.

## Run the tests

```sh
dotnet test tests --configuration Release
```

The xUnit suite uses synthetic inputs and runs without a server. The first restore downloads test packages from NuGet.

## Scope

DEMO is a fictional unit. The preview has no network delivery, persistent ledger, real payment rail or chain reorganization handling. Expiry is a scenario flag. It does not reconstruct the order of historical events.

## Usage

Published for portfolio review and local evaluation. See [LICENSE](LICENSE) for terms.
