# TeachBack AI

**The best way to learn is to teach.** Curio is the repository for TeachBack AI, a competition prototype in which a learner teaches Alex, a virtual beginner. Alex asks for explanations and examples. Find My Mistake lets the learner correct a reviewed misconception in the same conversation.

## Run on Windows

Install the .NET 8 SDK. In PowerShell, open the directory containing TeachBackAI.sln and run:

```powershell
dotnet restore
dotnet build --no-restore
dotnet test --no-build
dotnet run --project .\TeachBackAI.Web --launch-profile http
```

Open **http://localhost:5136**. On first startup EF Core migrates a local SQLite database in the web project. The three topic cards and their misconceptions are seeded by the migration. Each browser workspace gets one fictional example report. Bootstrap and Chart.js are bundled locally.

## Live Gemini mode

1. Sign in to [Google AI Studio](https://aistudio.google.com/apikey), choose an eligible project and create an API key. Review the project's quotas, billing settings and [API terms](https://ai.google.dev/gemini-api/terms). Use fictional data for competition demonstrations.
2. From the solution directory, run the following in PowerShell. Paste the key at the masked prompt. The command stores it in your local development user secrets.
   
   ```powershell
   $key = Read-Host "Gemini API key" -AsSecureString
   dotnet user-secrets set "Gemini:ApiKey" ([System.Net.NetworkCredential]::new('', $key).Password) --project .\TeachBackAI.Web
   Remove-Variable key
   $env:Gemini__Demo = "false"
   dotnet run --project .\TeachBackAI.Web --launch-profile http
   ```

3. Open Settings to check configuration. A reply marked **Gemini** confirms that a live request succeeded. Gemini generates opening questions and follow-ups on demand. Recent questions from the same learner and topic help vary new sessions. Challenges draw on reviewed misconceptions. Conversations send the bounded, ordered transcript to the official Google GenAI .NET SDK. The server discovers available models and prefers a stable Flash text model. To select a specific model, set `$env:Gemini__Model` to a generateContent model ID available to your key before starting the app. Server deployments can use the environment variable `Gemini__ApiKey`.

## Offline competition mode

No key is needed. To force demo mode on a configured computer, stop the app and run:

```powershell
$env:Gemini__Demo = "true"
dotnet run --project .\TeachBackAI.Web --launch-profile http
```

Offline practice uses sets of five short-answer checks, with 20 points per correct term or value. Skipped, incorrect and unfinished checks earn zero. Previously unseen cards are prioritized per learner and topic. If the question service fails, the room switches to this labeled practice set; its score covers only those checks. Unavailable live assessments and historical sample reports display as ungraded. To restore live mode, remove the environment override with `Remove-Item Env:Gemini__Demo` and restart.

## Two-minute demonstration

1. Show the dashboard and start **IP addresses and MAC addresses**.
2. Explain that IP addresses support routing across networks and MAC addresses identify interfaces on the local link. Answer Alex's follow-up with an example of a laptop contacting a remote server.
3. Choose **Find My Mistake** in the room. Identify the false claim and explain what a router does to the link-layer header on the outgoing hop. Answer the verification question.
4. Finish the session. Show the five rubric scores, strengths, mistakes and next activity. In offline mode, review the answer key and practice score.
5. Open **Session history**, revisit the report and expand the saved transcript. On the dashboard, completed live assessments contribute to the Chart.js progress trend.

## Structure and technologies

| Path | Responsibility |
| --- | --- |
| TeachBackAI.sln | .NET 8 solution |
| TeachBackAI.Web/Program.cs | ASP.NET Core setup, protected browser identity, antiforgery, limits, POST endpoints |
| TeachBackAI.Web/Components/App.razor, Routes.razor, Layout/ | Server-rendered Blazor shell and navigation |
| TeachBackAI.Web/Components/Pages/ | Dashboard, topic library and challenge selection, teaching room, reports, history, configuration |
| TeachBackAI.Web/Components/Shared/ | Session lists, form tokens, shared workspace context and progress charts |
| TeachBackAI.Web/Data/ | Entities, SQLite context, reviewed curriculum |
| TeachBackAI.Web/Data/Migrations/ | EF Core migration and model snapshot |
| TeachBackAI.Web/Services/Classroom.cs | Ownership queries, atomic session transitions, concurrency checks |
| TeachBackAI.Web/Services/Gemini.cs | Official Google.GenAI SDK, mode instructions, model discovery, question fallback |
| TeachBackAI.Web/Services/Reports.cs | Live assessment JSON validation and rubric boundaries |
| TeachBackAI.Web/wwwroot/ | Responsive CSS, Bootstrap 5, Chart.js and form loading state |
| TeachBackAI.Tests/ | xUnit workflow and rubric tests against migrated in-memory SQLite |
| scripts/smoke.py | Playwright end-to-end demo and isolation checks |
| .config/dotnet-tools.json | Local EF Core CLI tool |

The rubric allocates 30 points to accuracy, 25 to conceptual understanding and 15 each to clarity, examples and misconception correction. The backend validates individual scores and calculates the total. Each session supports 12 explanations up to 2,000 characters. Adding topics requires curriculum data and a migration.

## Tests and database maintenance

```powershell
dotnet test
dotnet tool restore
dotnet ef migrations list --project .\TeachBackAI.Web
```

Optional browser test against the running demo app, from a second PowerShell window:

```powershell
py -m pip install playwright
py -m playwright install chromium
py .\scripts\smoke.py http://localhost:5136
```

## Scope and privacy

The app is intended for a local university demonstration. It uses an anonymous browser workspace. The cookie grants access to its records for up to 90 days. Clearing the cookie loses access, and people sharing a browser profile share that workspace. Authentication, cross-device recovery, automatic record deletion and production hosting are outside this version. Keep the database and ASP.NET data-protection keys private; configure HTTPS and durable protected storage before hosting. Live mode shares the transcript and topic with Google for processing. Keep personal information out of conversations and review the applicable tier conditions before introducing real student data.

Live responses depend on credentials, model access and quota. AI feedback is an estimate and can be incorrect. The progress chart includes graded sessions and excludes ungraded reports. The suite uses a controlled model double to check transcript handling without consuming provider quota.
