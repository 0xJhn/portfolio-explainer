# Portfolio Explainer

Answers the question "why did this client's portfolio drop 4% this month?" for portfolios that mix stocks, bonds and crypto.

The code calculates what each holding contributed. The explanation only puts those figures into words, and any text containing a figure that was not calculated is rejected.

All clients are fictional and all prices are invented. This is not investment advice.

## Run it

You need the .NET 9 SDK and Node.js 24. No accounts, keys or database.

Start the API:

```powershell
dotnet run --project src/PortfolioExplainer.Api
```

In a second terminal, start the page and open http://localhost:4200:

```powershell
cd web
npm install
npm start
```

## Test it

```powershell
dotnet test
```

```powershell
cd web
npm test -- --watch=false
```

## Structure

One application, split into modules with one-way dependencies.

| Project | Responsibility |
|---|---|
| `PortfolioExplainer.Portfolio` | Clients and their holdings |
| `PortfolioExplainer.MarketData` | Prices and exchange rates |
| `PortfolioExplainer.Analysis` | Splits the return into contributions per holding |
| `PortfolioExplainer.Explanation` | Turns a report into text and checks its figures |
| `PortfolioExplainer.Api` | REST endpoints, and the only place that picks implementations |
| `web` | Angular page |

It is a modular monolith rather than microservices because one small team, one deployment and one data set do not need network calls in between. The modules only meet through interfaces and records, so one can still be split off later.

Three interfaces are meant to be replaced:

- `IPortfolioStore`: a database instead of sample clients
- `IPriceSource`: real market data instead of invented prices
- `IExplanationGenerator`: an AI model instead of the fixed template

## API

| Endpoint | Returns |
|---|---|
| `GET /api/clients` | Clients |
| `GET /api/months` | Months that have a report |
| `GET /api/clients/{id}/attribution?month=2026-11` | The calculated figures |
| `GET /api/clients/{id}/explanation?month=2026-11` | The explanation |

## Known limits

- The calculation assumes nothing was bought, sold, deposited or withdrawn during the month.
- The figure check confirms that a number was calculated. It does not notice a correct number attached to the wrong holding, or a gain described as a loss.
- There is no sign-in, so do not put real client data in it.
