# Portfolio Explainer

Answers the question "why did this client's portfolio drop 4% this month?" for portfolios that mix stocks, bonds and crypto.

The code calculates what each holding contributed. An AI model then puts those figures into words, and any text containing a figure that was not calculated is rejected. Without a model, a fixed template writes the explanation.

You can look back 60 months, and add, change and delete clients. A new client starts with random holdings that suit a type of investor.

All clients are fictional. Crypto prices come from [Bitstamp](https://www.bitstamp.net) and exchange rates from the European Central Bank, through [Frankfurter](https://frankfurter.dev). Stock and bond prices are invented. This is not investment advice.

## Run it

You need the .NET 10 SDK and Node.js 24. No accounts or keys.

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

## Data

**Prices.** The API loads all prices once, when it starts. If that fails, it uses invented prices for everything and the page says so. It never mixes the two for one coin, because a real start price with an invented end price would give a meaningless return. To work offline, set `Prices:Provider` to `Sample` in `appsettings.json`.

A month runs from the closing price on the last day of the month before to the closing price on its own last day.

Companies that want to use Bitstamp's data commercially need a licence from Bitstamp.

**Clients.** Clients are saved in a SQLite file, `src/PortfolioExplainer.Api/portfolios.db`, which is created with 12 sample clients on the first start. Delete the file to start again.

## Use an AI model

The model runs on your own computer through [Ollama](https://ollama.com), so it is free and no data leaves your machine. Install Ollama, then download the model once (3.3 GB, runs best with about 4 GB of free video memory):

```powershell
ollama pull qwen3.5:4b
```

Start the API with the `ollama` profile instead:

```powershell
dotnet run --project src/PortfolioExplainer.Api --launch-profile ollama
```

The first explanation is slow because the model has to load. To use another model, change `Ai:Model` in `appsettings.json`.

How the model is kept honest:

- It only gets finished figures, already sorted into what pulled the portfolio down and what pushed it up, so it never calculates.
- Every figure in its text must appear in the calculation. Otherwise the template text is shown.
- If it fails or takes longer than 60 seconds, the template text is shown.
- It never receives the client's name.
- The page says who wrote the text, and why if the template took over.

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

Three interfaces hide the parts most likely to change:

- `IPortfolioStore`: where clients are kept. `DatabasePortfolioStore` uses Entity Framework Core with SQLite
- `IPriceSource`: market data. `RealCryptoPriceSource` adds real crypto prices on top of `SamplePriceSource`, and stocks could follow the same way
- `IExplanationGenerator`: another way to write the text. `AiExplanationGenerator` works with any `IChatClient`, so a cloud model only needs a new line in `ExplanationSetup`

## API

| Endpoint | Returns |
|---|---|
| `GET /api/clients` | Clients |
| `POST /api/clients` | Adds a client |
| `GET`, `PUT`, `DELETE /api/clients/{id}` | One client with their holdings |
| `GET /api/instruments?month=2026-11` | What a client can hold, with prices at the start of the month |
| `GET /api/templates` | Types of investor |
| `GET /api/templates/{id}/draft?month=2026-11` | A random portfolio that suits one, not saved. Use `random` for any type |
| `GET /api/months` | Months that have a report |
| `GET /api/prices` | Whether the prices are real or invented |
| `GET /api/clients/{id}/attribution?month=2026-11` | The calculated figures |
| `GET /api/clients/{id}/explanation?month=2026-11` | The explanation |

## Known limits

- The calculation assumes nothing was bought, sold, deposited or withdrawn. Every month uses the holdings as they are now, so changing them changes older months too.
- The explanation says which holdings caused a change, not why their prices moved. That would need news sources.
- The figure check confirms that a number was calculated. It does not notice a correct number attached to the wrong holding, or a gain described as a loss. A person should read an AI text before it goes to a client.
- The database is created once and has no migrations. After a change to its tables, delete the file.
- There is no sign-in. Anyone who can open the app can change its clients, so do not put real client data in it.
