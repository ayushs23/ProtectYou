# ProtectYou Insurance Claims Workbench

A locally runnable claims workbench built for the CECI Fullstack Developer take-home. Adjusters can triage a multi-market caseload, manage claim lifecycle data, assign repair partners, exchange claim messages, upload and download evidence, review activity/audit history, and archive claims without destroying their audit trail.

## Stack and design

- **Backend:** .NET 10 Web API with four projects: Domain, Application, Infrastructure, and API. Application contracts and service interfaces point inward; EF Core repositories, SQL providers, and private attachment storage live in Infrastructure.
- **Database:** EF Core 10 with SQL Server migrations. Development defaults to SQLite so a SQL Server installation is not required for the first run. SQL Server is the production provider.
- **Frontend:** Angular 22 standalone components, lazy-loaded login/dashboard routes, typed API services, route guard, and bearer-token interceptor. ngx-bootstrap provides the profile dropdown; a small Bootstrap-compatible stylesheet avoids the full Bootstrap CSS cost.
- **Authentication:** ASP.NET Core JWT bearer validation. Local demo login is enabled only in Development. Production validates OAuth2/OIDC access tokens from a configured HTTPS authority; no production signing secret or local-password fallback is provided.
- **Logging/errors:** Serilog structured console/request logging and a Problem Details exception middleware with trace IDs.

See [docs/architecture.md](./docs/architecture.md) for boundaries, decisions, and trade-offs, and [docs/api-contract.md](./docs/api-contract.md) for the HTTP contract.

## Run locally

Prerequisites: .NET 10 SDK, Node.js compatible with Angular 22, npm, and PowerShell. SQL Server is optional for the local demo. **SSMS is a database client, not the SQL Server engine**; installing SSMS 22 does not replace the SQL Server service.

Open two terminals from the repository root.

**Terminal 1 — API**

```powershell
cd backend\ProtectYou.Api
dotnet run --urls http://localhost:5080
```

In Development, the API creates `protectyou-dev.db`, applies the SQL Server migration if SQL Server is selected, and seeds six sample claims on an empty database. Local attachments are kept under `backend\ProtectYou.Api\App_Data\attachments` and are not served from the web root.

**Terminal 2 — Angular**

```powershell
cd frontend
npm ci
npm start
```

Open `http://localhost:4200`. The Angular development proxy forwards `/api` and `/health` to port 5080.

Development-only demo credentials:

```text
adjuster@protectyou.local
Adjuster123!
```

The demo account is seeded in `appsettings.Development.json`; do not reuse it outside a local Development environment. Open `http://localhost:5080` for Swagger UI. API health is at `http://localhost:5080/health`, and the OpenAPI JSON is at `http://localhost:5080/openapi/v1.json`.

## Use SQL Server

Install/start a SQL Server Database Engine (Developer or Express is suitable for local development); connect to it with SSMS 22. Override the connection string through the environment rather than committing credentials:

```powershell
$env:Database__Provider = 'SqlServer'
$env:ConnectionStrings__ClaimsDb = 'Server=localhost;Database=ProtectYouClaims;Trusted_Connection=True;TrustServerCertificate=True'
cd backend\ProtectYou.Api
dotnet run --urls http://localhost:5080
```

Development startup applies migrations and seeds demo records to a new SQL Server database. For a non-Development deployment, configure `Database__Provider=SqlServer`, `ConnectionStrings__ClaimsDb`, `Jwt__Authority` (HTTPS), and `Jwt__Audience`, then apply migrations before starting the API:

```powershell
dotnet tool install --global dotnet-ef --version 10.0.15
$env:ConnectionStrings__ClaimsDb = '<deployment connection string from your secret store>'
dotnet ef database update --project backend\ProtectYou.Infrastructure\ProtectYou.Infrastructure.csproj --startup-project backend\ProtectYou.Api\ProtectYou.Api.csproj --context ClaimsDbContext
```

Store production credentials in a secret manager or environment variables. Never put a real connection string or signing key in checked-in settings. SQL migrations are under `backend\ProtectYou.Infrastructure\Persistence\Migrations`.

## Workflows and data

- Claims are filtered by status/search and sorted by opened time, newest or oldest first. Dashboard counts cover open, in-progress, completed, overdue, and active liability; partner charts group active assignments.
- Claim creation/update, status changes, partner assignment, process notes, messages, file uploads, and archive actions are recorded in the claim audit trail.
- `DELETE /api/claims/{id}` is an **auditable soft archive**, not a physical delete. Archived claims disappear from active APIs/dashboard while their history and related records remain stored.
- Messages are a separate application service and API subresource. A `Partner` token may access only messages for a claim whose assigned repairer matches its authenticated name; all other claim operations require the `Adjuster` role.
- Attachments are isolated behind an attachment service/storage contract. The local adapter streams file content asynchronously to private disk; supported extensions are Word, Excel, PowerPoint, PDF, common images, and common video formats. The API limit is 25 MB per file.
- Claim liability values in this demo are displayed as USD. Multi-currency conversion and source-currency accounting are not implemented.

## Validate

```powershell
dotnet build ProtectYou.sln
dotnet test ProtectYou.sln
cd frontend
npm run build
```

The focused .NET tests cover claim creation/validation, archive audit retention, messaging authorization, attachment type validation, and an EF Core SQLite update/audit regression.

## Known gaps / next steps

1. Connect the Angular login route to the organization’s OIDC provider (PKCE/Authorization Code) for production; the API bearer validation is ready for an authority, but only the local demo login UI is wired.
2. Provide a partner work queue and partner identity mapping. The messaging service enforces assignment by authenticated partner name, but a partner claim-discovery/notification workflow is not part of this demo.
3. Replace local disk with private object storage, malware scanning/content inspection, and a durable background processing/outbox workflow for large uploads. Current upload is async streamed I/O, not a durable queue.
4. Add cursor pagination/virtualized tables for very large books of claims (the API caps each response at 100; current UI requests one page).
5. Add multi-currency amounts/exchange-rate provenance, claim concurrency/ETag handling, retention policies, and production monitoring/secrets management.
6. Add broader API and browser automation tests. No deployment pipeline is included, per the assessment.

The assessment asks for iterative Git history. This workspace began without Git metadata; review the generated files, initialize/version the repository, and commit the reviewed milestones before submission.
