# ContentPilot

[![CI](https://github.com/HusseinSKhazem/SocialMediaAgent/actions/workflows/ci.yml/badge.svg)](https://github.com/HusseinSKhazem/SocialMediaAgent/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![Claude](https://img.shields.io/badge/AI-Claude%20%2B%20OpenAI-D97757)

Daily AI content strategy for serious creators and founders. One repo, one solution,
one deploy: Razor Pages + Minimal APIs on .NET 10, Postgres, Hangfire in-process,
Claude Sonnet 4.5 with an OpenAI fallback, real OAuth to five platforms.

> **Note on .NET version.** The original spec called for .NET 9. That SDK is no longer
> distributed via the Ubuntu apt feeds this project targets, and .NET 10 is the
> current LTS (Nov 2025). The solution targets `net10.0` end-to-end.

## Prerequisites

- **.NET 10 SDK** — `dotnet --version` should print `10.0.x`
- **PostgreSQL 16+** reachable over the connection string in `appsettings.json`
- **Tailwind standalone CLI** (optional, only if you want to recompile the CSS) —
  [releases here](https://github.com/tailwindlabs/tailwindcss/releases). The
  committed `wwwroot/css/site.css` is hand-authored against the same tokens so the
  app ships without a build step.

## Project layout

```
ContentPilot.slnx
src/
├── ContentPilot.Domain          # Pure C#, zero deps
├── ContentPilot.Application     # Use cases, IAiProvider, ISocialPlatformAdapter
├── ContentPilot.Infrastructure  # EF Core, AES-GCM, Hangfire, Claude/OpenAI, adapters
└── ContentPilot.Web             # Razor Pages + Minimal APIs, the deployable
tests/ContentPilot.Tests         # xUnit + FluentAssertions — Domain + Application
tools/seed                       # Seeder console app
```

Layering is enforced by project references: `Domain` → nothing, `Application` → `Domain`,
`Infrastructure` → `Application` + `Domain`, `Web` → `Application` + `Infrastructure`.

## First-time setup

```bash
# 1. Clone + restore
git clone <url> ContentPilot && cd ContentPilot
dotnet restore

# 2. Create a Postgres database
createdb contentpilot
createuser contentpilot --pwprompt

# 3. Generate a 32-byte AES-GCM key for token encryption
openssl rand -base64 32

# 4. Configure user-secrets for the Web project
cd src/ContentPilot.Web
dotnet user-secrets set 'TokenProtection:Keys:k1' '<paste the base64 key>'
dotnet user-secrets set 'ConnectionStrings:Postgres' 'Host=localhost;Port=5432;Database=contentpilot;Username=contentpilot;Password=<pw>'
dotnet user-secrets set 'Ai:Claude:ApiKey' 'sk-ant-...'
dotnet user-secrets set 'Ai:OpenAi:ApiKey' 'sk-...'

# 5. Apply migrations
dotnet ef database update --project ../ContentPilot.Infrastructure --startup-project .

# 6. Seed a demo user + synthetic brief (optional)
cd ../../tools/seed
dotnet run

# 7. Run the app
cd ../../src/ContentPilot.Web
dotnet run
```

Open `https://localhost:5001`. The landing page shows the marketing pitch; the
post-login dashboard lives at `/app` (aliased to `/app/brief`).

The Hangfire dashboard is mounted at `/ops/jobs` and requires the `Admin` role.

## Required user-secrets / env vars

| Key | Purpose | Required to run |
| --- | --- | --- |
| `ConnectionStrings:Postgres` | App + Hangfire + Identity database | Yes |
| `TokenProtection:ActiveKeyId` | Current encryption key id (`k1` by default) | Yes |
| `TokenProtection:Keys:k1` | 32-byte, base64 AES-GCM key | Yes |
| `Ai:Claude:ApiKey` | Anthropic API key (primary provider) | Yes for real briefs |
| `Ai:OpenAi:ApiKey` | OpenAI API key (fallback provider) | Optional but recommended |
| `Auth:Google:ClientId` / `:ClientSecret` | Google external login | Optional |
| `Social:Instagram:AppId` / `:AppSecret` / `:RedirectUri` | Instagram Graph app | Required to connect Instagram |
| `Social:TikTok:ClientKey` / `:ClientSecret` / `:RedirectUri` | TikTok developer app | Required to connect TikTok |
| `Social:YouTube:ClientId` / `:ClientSecret` / `:RedirectUri` | Google Cloud OAuth client | Required to connect YouTube |
| `Social:X:ClientId` / `:ClientSecret` / `:RedirectUri` | X API v2 app | Required to connect X |
| `Social:LinkedIn:ClientId` / `:ClientSecret` / `:RedirectUri` | LinkedIn app | Required to connect LinkedIn |
| `Social:Instagram:WebhookVerifyToken` | Meta webhook verification string | Only if webhooks enabled |
| `Cron:TriggerToken` | Shared secret for external cron triggers | Only if using `/api/cron/*` |

Nothing sensitive lives in `appsettings.json`. Use `dotnet user-secrets` in dev and
real environment variables in prod.

## Registering the platform apps

Each platform's app must be configured with the redirect URI below (adjust host
for your deployment):

| Platform | Redirect URI | Where to register |
| --- | --- | --- |
| Instagram | `/api/oauth/instagram/callback` | Meta for Developers → Instagram Basic Display / Instagram Graph app. Add scopes `instagram_business_basic`, `instagram_business_content_publish`, `instagram_business_manage_insights`. |
| TikTok | `/api/oauth/tiktok/callback` | TikTok for Developers → Content Posting API. `user.info.basic`, `video.list`, `video.publish`. |
| YouTube | `/api/oauth/youtube/callback` | Google Cloud Console → OAuth 2.0 Client ID → Web app. Enable YouTube Data API v3 + YouTube Analytics API. |
| X | `/api/oauth/x/callback` | developer.x.com → Project/App → OAuth 2.0 with PKCE. Scopes `tweet.read tweet.write users.read offline.access`. |
| LinkedIn | `/api/oauth/linkedin/callback` | linkedin.com/developers → App → OAuth 2.0 scopes. |

## Running the app

- **Dev:** `dotnet run --project src/ContentPilot.Web`
- **Tests:** `dotnet test`
- **Tailwind (optional rebuild):** `tailwindcss -i src/ContentPilot.Web/wwwroot/css/site.input.css -o src/ContentPilot.Web/wwwroot/css/site.css --minify`

## Publishing for production

The app is a single self-contained deployable.

```bash
dotnet publish src/ContentPilot.Web -c Release -o ./publish --self-contained false
```

Then run behind Kestrel with systemd or IIS:

```ini
# /etc/systemd/system/contentpilot.service
[Unit]
Description=ContentPilot
After=network.target postgresql.service

[Service]
WorkingDirectory=/srv/contentpilot
ExecStart=/usr/bin/dotnet /srv/contentpilot/ContentPilot.Web.dll
Restart=always
User=www-data
Environment=ASPNETCORE_ENVIRONMENT=Production
Environment=ASPNETCORE_URLS=http://127.0.0.1:5000
EnvironmentFile=/etc/contentpilot/secrets.env

[Install]
WantedBy=multi-user.target
```

Put Caddy or Nginx in front for TLS and forward to `127.0.0.1:5000`.
Hangfire runs in the same process — no separate worker is required.

## Scheduled jobs

All jobs run in-process via Hangfire (Postgres storage).

| Job | Cadence | What it does |
| --- | --- | --- |
| `refresh-oauth-tokens` | hourly | Refreshes tokens expiring within 2h. |
| `sync-account-metrics:<accountId>` | every 6h per account | Pulls reach/engagement + 25 most recent posts. |
| `scan-competitors:<userId>` | every 12h per user | Pulls top posts for tracked handles. |
| `generate-daily-brief:<userId>` | daily at 07:00 local per user | Produces the Daily Brief. |
| `publish-scheduled-post` | on schedule | Publishes a scheduled post via the platform adapter. |

The dashboard lives at `/ops/jobs` (admin-only).

## AI provider fallback

Claude Sonnet 4.5 is primary. On repeated 5xx / rate-limits or schema violations,
the orchestrator falls back to OpenAI (`gpt-4o`). Both providers validate the
`DailyBriefDto` with FluentValidation before the result is persisted. See
`Infrastructure/Ai/AiOrchestrator.cs`.

## Token encryption

Tokens are encrypted with AES-256-GCM (see `Infrastructure/Crypto/AesGcmTokenProtector.cs`).
Each `SocialAccount.Token` stores the ciphertext and the `keyId` used, so rotating
keys is straightforward: add a new key, flip `TokenProtection:ActiveKeyId`, and
new writes use the new key while reads still decrypt historical data.

## Platform adapter coverage

| Platform | OAuth | Metrics read | Posts read | Publish | Notes |
| --- | --- | --- | --- | --- | --- |
| Instagram | implemented | implemented | implemented | implemented (image + Reels container flow) | Primary end-to-end path. |
| TikTok | implemented | scaffold | scaffold | scaffold | Content Posting API requires app review. |
| YouTube | implemented | scaffold | scaffold | scaffold | Data API + Analytics; videos.insert needs resumable upload. |
| X | implemented (PKCE) | scaffold | scaffold | scaffold | Metrics require elevated tier. |
| LinkedIn | implemented | scaffold | scaffold | scaffold | Marketing Developer Platform approval for org analytics. |

Each adapter implements `ISocialPlatformAdapter` and degrades to `PlatformAdapterException(scopeOrApprovalIssue: true)`
rather than crashing the daily job when an endpoint isn't reachable.

## Design system

- Near-black `#0B0B0C`, off-white `#F4F2ED`, single accent ochre `#B8894A`.
- Fraunces (display), Inter (body), JetBrains Mono (numerics) — served via Bunny Fonts (no Google CDN).
- 2–4px radii, 1px hairlines, density over chrome. No gradients, no glassmorphism.

## License

TBD.
