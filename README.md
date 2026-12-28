# Portfolio Explainer

https://github.com/user-attachments/assets/7bcd648b-e61d-4e96-8abe-4eb7ebafc47e

Answers the question "why did this client's portfolio drop 4% this month?" for portfolios that mix stocks, bonds and crypto.

The code calculates what each holding contributed. An AI model then puts those figures into words. A text is rejected when it contains a figure that was not calculated, or says that something rose when it fell. Without a model, a fixed template writes the explanation.

![The portfolio screen in the dark theme](docs/portfolio-dark.jpg)

- **Portfolio** shows one client in one month: the return, the explanation, and a chart that walks from zero to that return one holding at a time.
- **Clients** shows everyone in that month, with the biggest losses first. You can add, change and delete clients. A new one starts with random holdings that suit a type of investor.
- **Market** shows what every instrument did in each of the last 60 months.

There is a dark and a light theme, it works on a phone, and Ctrl+K finds any client or instrument.

![The market screen in the light theme](docs/market-light.jpg)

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
- The same happens when it moves a holding, the portfolio or the exchange rates the wrong way, such as "Bitcoin rose" when it fell.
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

One application in four layers. Each layer only knows the ones above it in this table, and a test fails when that changes.

| Project | Responsibility |
|---|---|
| `PortfolioExplainer.Domain` | The calculation, and what a portfolio, a month and a price are. Depends on nothing |
| `PortfolioExplainer.Application` | What the app can do: manage clients, make reports, explain them and check the text |
| `PortfolioExplainer.Infrastructure` | The outside world: the database, Bitstamp, Frankfurter and the AI model |
| `PortfolioExplainer.Api` | REST endpoints, and errors as problem details |

It is one application rather than microservices because one small team, one deployment and one data set do not need network calls in between.

The endpoints only use interfaces. These hide the parts most likely to change:

- `IPortfolioStore`: where clients are kept. `DatabasePortfolioStore` uses Entity Framework Core with SQLite
- `IPriceSource`: market data. `RealCryptoPriceSource` adds real crypto prices on top of `SamplePriceSource`, and stocks could follow the same way
- `IExplanationGenerator`: another way to write the text. `AiExplanationGenerator` works with any `IChatClient`, so a cloud model only needs another client in the `DependencyInjection` class of the infrastructure

The page in `web/src` uses Angular with signals and no UI library:

| Folder | Contents |
|---|---|
| `app/core` | API calls, their types, formatting, the theme and the chosen month |
| `app/shared` | Pieces that more than one screen uses, such as the month chart |
| `app/layout` | The frame around every screen, and the search |
| `app/features` | One folder per screen |
| `styles` | Design tokens for both themes, and the base styles |

Colours have one job each. Aqua is a gain, ember is a loss, orchid is what you can click or have selected, and champagne marks the chosen month in the dark theme. Gains and losses also always have a sign, so nobody depends on colour alone.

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
| `GET /api/market` | Prices and returns of every instrument in every month |
| `GET /api/prices` | Whether the prices are real or invented |
| `GET /api/clients/{id}/attribution?month=2026-11` | The calculated figures |
| `GET /api/clients/{id}/explanation?month=2026-11` | The explanation |
| `GET /api/clients/{id}/history` | The value and return in every month |
| `GET /api/overview?month=2026-11` | All clients in one month |
| `GET /openapi/v1.json` | The description of this API |

`month` is required where it is shown. An unknown client or month gives a 404. Invalid input gives a 400, with the reason per field for a client.

## Known limits

- The calculation assumes nothing was bought, sold, deposited or withdrawn. Every month uses the holdings as they are now, so changing them changes older months too.
- The explanation says which holdings caused a change, not why their prices moved. That would need news sources.
- The checks do not notice a correct number attached to the wrong holding, or a wrong claim about which holding mattered most. The chart next to the text shows both. The direction check only knows common words such as "rose", "fell" and "took", so an unusual sentence can slip through or be rejected by mistake. A person should read an AI text before it goes to a client.
- The database is created once and has no migrations. After a change to its tables, delete the file.
- There is no sign-in. Anyone who can open the app can change its clients, so do not put real client data in it.
