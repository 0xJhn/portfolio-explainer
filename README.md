# Portfolio Explainer

https://github.com/user-attachments/assets/f3ad87bc-1139-4f37-a326-6e29081f2c1e

A client calls their private banker and asks: "Why did my portfolio drop 3% last month?"

Portfolio Explainer gives the banker the answer. It shows which holdings caused the change and how much each one counted, and it drafts an explanation in plain language. It works for portfolios that mix stocks, bonds and crypto.

Built with .NET 10, Angular and a small AI model that runs on your own computer.

## What it does

1. You choose a client and a month.
2. The app calculates what each holding did to the total. For example: ASML fell 6.3%, and that took 1.8 percentage points off the portfolio's return.
3. A chart shows how those parts add up to the total return.
4. A short text explains the same in a few sentences. An AI model writes it, or a fixed template when no model is turned on.

![The portfolio screen in the dark theme](docs/portfolio-dark.jpg)

The app has three screens:

- **Portfolio** shows one client in one month: the return, the explanation, and a chart that walks from zero to that return one holding at a time.
- **Clients** shows everyone in that month, with the biggest losses first. You can add, change and delete clients. A new one starts with random holdings that suit a type of investor.
- **Market** shows what every instrument did in each of the last 60 months.

There is a dark and a light theme, it works on a phone, and Ctrl+K finds any client or instrument.

![The market screen in the light theme](docs/market-light.jpg)

All clients are fictional. Crypto prices come from [Bitstamp](https://www.bitstamp.net) and exchange rates from the European Central Bank, through [Frankfurter](https://frankfurter.dev). Stock and bond prices are invented. This is not investment advice.

## How the AI model works in it

**The code calculates, the AI model only finds the words, and the code checks what it wrote.** Language models write good sentences but can get figures wrong, and in a text about someone's money a wrong figure is worse than a dull sentence.

```mermaid
flowchart LR
    data["Holdings<br/>and prices"] --> calc["Code<br/>calculates"]
    calc --> ai["AI model<br/>writes a text"]
    ai --> check{"Code checks<br/>the text"}
    check -->|passes| show["Text<br/>is shown"]
    check -->|fails| template["Template text<br/>is shown instead"]
```

**1. The code calculates.** It compares the value of every holding at the start and the end of the month, and separates what the price did from what the exchange rate did.

**2. The model gets a short list of facts.** The figures are finished and already sorted into what pulled the portfolio down and what pushed it up, with at most three holdings on each side. Besides its instructions, this is everything it gets for the sample client De Vries in October 2026:

```text
Month: October 2026
Result: the portfolio fell 3.1%, from EUR 142,757 to EUR 138,285, a loss of EUR 4,472
Holdings that pulled the portfolio down, largest effect first:
- ASML fell 6.3% and took 1.8 percentage points off the return
- Bitcoin fell 5.8% and took 0.6 percentage points off the return
- Ethereum fell 14.8% and took 0.5 percentage points off the return
No holding pushed the portfolio up by a noticeable amount.
Exchange rates: softened the loss by EUR 443
```

**3. The model writes the text.** Its instructions are to write 3 to 5 plain sentences, to copy figures exactly, and not to calculate, give advice or make up reasons. This is what `qwen3.5:4b` wrote:

> The portfolio fell 3.1% in October 2026, from EUR 142,757 to EUR 138,285, a loss of EUR 4,472. The largest negative impact came from ASML, which fell 6.3% and took 1.8 percentage points off the return. Bitcoin fell 5.8% and took 0.6 percentage points off the return, while Ethereum fell 14.8% and took 0.5 percentage points off the return. Exchange rates softened the loss by EUR 443.

**4. The code checks the text.** Every figure in it must appear in the calculation. It also may not move a holding, the portfolio or the exchange rates the wrong way, such as "Bitcoin rose" when it fell.

**5. There is always an explanation.** When a check fails, or the model gives no answer within 60 seconds, the template text is shown. The page says who wrote the text, and why if the template took over.

The model does not know why prices moved, because it gets no news. It also never receives the client's name, and it is used as it comes, without training on this data. The checks do not catch everything: see [Known limits](#known-limits).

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

## Turn on the AI model

Without this step, the template writes every explanation.

The model runs on your own computer through [Ollama](https://ollama.com), so it is free and no client data leaves your machine. Install Ollama, then download the model once (3.3 GB, runs best with about 4 GB of free video memory):

```powershell
ollama pull qwen3.5:4b
```

Start the API with the `ollama` profile instead:

```powershell
dotnet run --project src/PortfolioExplainer.Api --launch-profile ollama
```

The first explanation is slow because the model has to load. To use another model, change `Ai:Model` in `appsettings.json`.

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
