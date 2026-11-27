# PersonaUX

PersonaUX is a two-application designathon prototype for AI-assisted persona-based UX testing.

## Applications

1. **DemoShop** (`apps/DemoShop`) — React checkout experience under test.
2. **PersonaUX** (`apps/PersonaUX`) — React testing control plane.
3. **PersonaUX API** (`backend/PersonaUX.Api`) — .NET 8 persistence, workflows, reports, orchestration, and demo-safe AI contract.
4. **Automation** (`automation`) — Playwright, Axe-Core, screenshots, traces, timelines, and DOM evidence.

## Technology

- React, TypeScript, Vite
- .NET 8 Minimal API
- Entity Framework Core SQLite
- Playwright and Chromium
- Axe-Core WCAG 2 A/AA scanning
- Azure OpenAI GPT-4o-ready demo integration
- GitHub Actions Windows CI

## Windows quick start

```powershell
powershell -ExecutionPolicy Bypass -File .\setup.ps1
powershell -ExecutionPolicy Bypass -File .\launch-all.ps1
```

URLs:

- Platform: http://localhost:5173
- Demo application: http://localhost:4173
- API: http://localhost:5200
- Swagger: http://localhost:5200/swagger
- Health: http://localhost:5200/api/health

The platform remains usable in demo mode when .NET, Playwright, or Azure credentials are unavailable.

## Five-minute demo walkthrough

1. Open PersonaUX and show the UX health dashboard.
2. Select **New test run**.
3. Choose the purchase journey and synthetic personas.
4. Open **Test runs** to inspect run state.
5. Open **Findings** and move a finding through the review workflow.
6. Open **Replay** to inspect recorded journey events.
7. Open **Versions** to compare v3.1 and v3.2.
8. Open **Reports** and export JSON or open the executive report.

## Playwright evidence

From `automation`:

```powershell
npm.cmd run test
```

Artifacts are written to `automation/artifacts`, including:

- Persona screenshots
- Replay timeline JSON
- Synthetic DOM snapshots
- Axe accessibility evidence
- Console and network failures
- HTML and JSON Playwright reports

## Azure OpenAI configuration

Configure environment variables or user-secrets rather than source control:

- `AzureOpenAI__Endpoint`
- `AzureOpenAI__Deployment`
- `AzureOpenAI__ApiKey`

Default deployment name: `gpt-4o`.

No credentials are required for local demo mode. Production deployments should use Azure Key Vault, managed identity, private networking, and role-based authorization.

## Privacy and synthetic data

All demo personas and form values are synthetic. Screenshots and DOM snapshots must not contain real credentials or personal data. Production deployments should add screenshot redaction, retention policies, deletion jobs, privacy notices, audit exports, and artifact encryption.

## Architecture boundaries

- React consumes REST APIs and gracefully falls back to cached demo data.
- EF Core SQLite stores local runs and evidence metadata.
- A hosted worker monitors running tests and launches Playwright.
- Playwright executes isolated persona contexts and creates evidence.
- Axe-Core identifies WCAG violations.
- Azure OpenAI is optional and may generate explanations and executive summaries.

## Current limitations

- A live Azure OpenAI request is not yet required for demo startup.
- Replay controls and PDF generation are presentation-ready UX enhancements and should be connected to stored screenshot evidence before production use.
- Authentication and RBAC are represented in the domain model but require Entra ID integration before deployment.
- The .NET SDK must be installed to compile and start the API locally.
- Artifact URLs should be replaced with private, authenticated storage in Azure Storage or Blob Storage.

## Azure deployment direction

Recommended production resources:

- Azure App Service or Azure Container Apps for API
- Azure Static Web Apps for React
- Azure SQL or PostgreSQL for persistent data
- Azure Blob Storage for artifacts
- Azure OpenAI for GPT-4o
- Azure Key Vault and managed identity for secrets
- Application Insights for telemetry
- Microsoft Entra ID for identity and RBAC
- Azure Container Apps Jobs or Azure Functions for browser execution
