# BR Tools

README is Ai Generated

A collection of .NET tools for scraping and processing the [Maldives Business Registry](https://business.egov.mv/BusinessRegistry) into a structured MongoDB database.

## Personal wisdom

i havent touched this code for months and frankly dont remember making half of this.  
if anyone want to fix it up feel free to do so.    
if you look at the code and wonder why tf did he do it this way the answer is cause it worked with the least amount of effort    
why is it spit into multiple projects? cause it took the least amount of effort    
why are paths hard coded? least amount of effort     

you can run multiple BRSpider_Company at once i think? idk i remember doing some bs to make this scale 
## Projects

| Project | Description |
|---|---|
| `BRSpider_Search` | Scrapes search results using every 3-letter combination (aaa–zzz) |
| `BRSpider_Company` | Scrapes individual company detail pages from a MongoDB work queue |
| `BRSearchReader` | Parses `.srch.txt` output from BRSpider_Search into JSON |
| `BRCompanyReader` | Parses `.bsn.txt` output from BRSpider_Company into JSON |
| `BR_DB_Importer` | CLI tool for importing/managing data in MongoDB |
| `BR.Lib` | Shared data models |

## Pipeline Overview

```
BRSpider_Search  →  .srch.txt files  →  BRSearchReader  →  no_dupe_data.json
                                                                     ↓
                                                            BR_DB_Importer (import URLs)
                                                                     ↓
BRSpider_Company  →  .bsn.txt files  →  BRCompanyReader  →  output.json
                                                                     ↓
                                                            BR_DB_Importer (upload data)
```

1. **BRSpider_Search** sweeps the search endpoint with every 3-letter term, saving raw HTML (base64-encoded) to `.srch.txt` files.
2. **BRSearchReader** decodes and parses those files into a deduplicated list of company URLs → `no_dupe_data.json`.
3. **BR_DB_Importer** imports those URLs into MongoDB as a work queue.
4. **BRSpider_Company** pulls batches of 128 URLs from MongoDB, scrapes each company's detail page, and writes raw HTML to `.bsn.txt` files. Multiple instances can run in parallel — items are claimed with a 20-minute timeout.
5. **BRCompanyReader** decodes and parses `.bsn.txt` files into structured company records → `output.json`.
6. **BR_DB_Importer** uploads the final structured data to MongoDB.

## Requirements

- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- MongoDB (default: `mongodb://localhost:27017/`)
- A Telegram bot (for progress/error notifications)

## Configuration

BRSpider_Search and BRSpider_Company read from a `settings.ini` file placed in the same directory as the executable.

**`settings.ini`**
```ini
BotToken=YOUR_TELEGRAM_BOT_TOKEN
ChatID=YOUR_TELEGRAM_CHAT_ID
NickName=Worker1
Start=0
End=17575
Delay=0.5
```

| Key | Description |
|---|---|
| `BotToken` | Telegram bot token for notifications |
| `ChatID` | Telegram chat ID to send messages to |
| `NickName` | Identifier for this worker instance (used in file names and messages) |
| `Start` | Start index into the search term list (0 = `aaa`) |
| `End` | End index (17575 = `zzz`) |
| `Delay` | Base delay in seconds between requests |

> **Note:** `settings.ini` is excluded from git. Never commit it — it contains secrets.

Both spiders also accept settings as command-line arguments (useful for running multiple workers via scripts):
```
BRSpider_Search <BotToken> <ChatID> <NickName> <Start> <End> <Delay>
```

## MongoDB Setup

The default connection string is `mongodb://localhost:27017/` with database `HydraCentral`. To change this, update `MDsettings` in `BRSpider_Company/Program.cs` and `BR_DB_Importer/Program.cs` before building.

## BR_DB_Importer Options

```
1. Import from no_dupe_data.json   → Seeds the URL work queue
2. Reset all claim times           → Resets stuck/partial scrape jobs
3. Upload data to DB               → Imports parsed output.json into MongoDB
4. Exit
```

## Intelligent Rate Limiting

Both spiders adapt their request delay automatically:
- 5 consecutive successes → delay decreases by 0.5s
- Any failure → delay increases by 0.5s
- Delay never drops below the configured base `Delay`

## Data Model

Each scraped company record includes:

- Name, Reference number, Address
- Type, Classification, Classified date
- Owner, Managing Director
- Directors (name + appointed date)
- Shareholders (name + join date)
- Business names
- Permits (number, type, status, issued/expiry dates)

## missing stuff

idk where the code for Hydra.Scrapper.Lib is. to get this code to work might need to rebuild or remove methods which depends on Hydra.Scrapper.Lib

if it throws an error about MongoDB use this
https://github.com/MvDevsUnion/Ashi.MongoInterface9
