# CloudSpend — Distributed Expense Management System

A small cloud-native expense tracker for the Cloud Computing project.

## Architecture
- Tier 1: Cloudflare DNS / proxy / TLS / WAF
- Tier 2: Static frontend (Cloudflare Pages)
- Tier 3: ASP.NET Core API container (Render)
- Tier 4: Neon PostgreSQL
- Tier 5: Cloudflare R2 receipts

## Features
Expense CRUD, monthly summary, category totals, receipt upload to R2, receipt links.

## Development rules for the course
Use GitHub Codespaces for project work. Do not run the project locally or use a local database.
No credentials should be committed. Configure secrets on Render and GitHub Actions.

## Deploy overview
1. Create Neon database and copy the pooled connection string.
2. Create an R2 bucket and API credentials.
3. Deploy backend on Render using this repository's Dockerfile.
4. Set Render environment variables (see `.env.example`).
5. Deploy `frontend/` to Cloudflare Pages.
6. Set Pages environment variable `API_BASE_URL` to your backend URL (without trailing slash).
   If using plain static Pages, instead edit `frontend/js/config.js` and commit your API URL.
7. Set `FRONTEND_ORIGIN` on Render to the exact Pages/custom-domain origin.
8. Add a Render deploy hook to GitHub Actions as `RENDER_DEPLOY_HOOK`.
9. Configure custom domain, Cloudflare DNS, Full (Strict), TLS 1.3, and WAF as applicable.

## API
- GET `/api/expenses`
- GET `/api/expenses/{id}`
- POST `/api/expenses`
- PUT `/api/expenses/{id}`
- DELETE `/api/expenses/{id}`
- GET `/api/expenses/summary`
- GET `/health` (database check, used by CI smoke test)
- POST `/api/receipts/presign` (returns a pre-signed R2 PUT URL; the browser uploads directly to R2)
- GET `/api/receipts/{key}` (signed receipt URL)

## Frontend
The API URL is configured in `frontend/js/config.js`. Replace the placeholder and commit.

## Important
This scaffold uses `EnsureCreated()` to create tables on first startup for a simple coursework demo.
For a production system, use EF Core migrations, authentication, stronger validation, and a private bucket with authorization.

## R2 bucket CORS (required for direct browser uploads)
In Cloudflare > R2 > your bucket > Settings > CORS policy, add:
```json
[{
  "AllowedOrigins": ["https://your-project.pages.dev"],
  "AllowedMethods": ["PUT", "GET"],
  "AllowedHeaders": ["Content-Type"],
  "MaxAgeSeconds": 3600
}]
```
Use your real frontend origin (and your custom domain once it exists).

## GitHub settings for the pipeline
- Secret `RENDER_DEPLOY_HOOK`: the Render deploy hook URL.
- Repository variable `API_BASE_URL`: e.g. `https://api.yourdomain.site` (used by the smoke test).
- Render env var `ENABLE_SWAGGER` should stay unset or `false` in production.

## Database migrations (replace EnsureCreated)
Run in a Codespace terminal, then replace `EnsureCreatedAsync()` with `MigrateAsync()` in `Program.cs`:
```
dotnet tool install --global dotnet-ef
dotnet ef migrations add InitialCreate --project backend/CloudSpend.Api
```
