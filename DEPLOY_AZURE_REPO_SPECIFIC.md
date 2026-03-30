# Personal Finance Tracker: Azure Deployment (Repo-Specific)

This guide is for this repository at:
- Backend: `backend` (.NET 9 API)
- Frontend: `frontend` (Vite + React)

Target architecture:
- Frontend: Azure Static Web Apps
- Backend: Azure App Service (Linux, .NET 9)
- Database: Azure Database for PostgreSQL Flexible Server

## 1. Prerequisites

1. Azure account and subscription.
2. GitHub repo connected.
3. Resource Group created (example: `finance-tracker-rg`).

## 2. Create PostgreSQL (Flexible Server)

Create a PostgreSQL Flexible Server in the same region as your apps.

Recommended starter settings:
- Tier: Burstable (`B1ms`)
- Public access: enabled (beginner-friendly)
- Add firewall rules for:
  - Your local IP
  - Azure services (if needed)

Create a database (example name): `finance_tracker`

Copy connection details and build this connection string:

```text
Host=<server>.postgres.database.azure.com;Port=5432;Database=finance_tracker;Username=<admin_user>;Password=<password>;SSL Mode=Require;Trust Server Certificate=true
```

## 3. Create Backend App Service

Create App Service with:
- Publish: Code
- Runtime stack: **.NET 9 (LTS/available .NET 9 option)**
- OS: Linux
- Region: same as DB/resource group

After creation, open:
`App Service -> Settings -> Environment variables`

Add these exact keys:

### Required
- `ASPNETCORE_ENVIRONMENT` = `Production`
- `ConnectionStrings__DefaultConnection` = `<your_full_postgres_connection_string>`
- `Jwt__Key` = `<long_random_secret_at_least_32_chars>`
- `Jwt__Issuer` = `PersonalFinanceTracker.Api`
- `Jwt__Audience` = `PersonalFinanceTracker.Client`
- `Jwt__AccessTokenMinutes` = `60`
- `Jwt__RefreshTokenDays` = `7`
- `Cors__AllowedOrigins__0` = `https://<your-static-web-app-domain>`
- `Features__ForceHttpsRedirection` = `true`

### First deployment only
- `Features__ApplyMigrationsOnStartup` = `true`

After first successful startup and table creation, set:
- `Features__ApplyMigrationsOnStartup` = `false`

### Optional (Swagger in production)
- `Features__EnableOpenApi` = `true`

Health endpoint:
- `GET https://<your-api-app>.azurewebsites.net/health`

## 4. Create Frontend Static Web App

Create Azure Static Web App connected to this repo.

Build configuration:
- App location: `frontend`
- Output location: `dist`

Set frontend build environment variable:
- `VITE_API_URL` = `https://<your-api-app>.azurewebsites.net/api`

Note:
- This repo already includes SPA routing config at `frontend/staticwebapp.config.json`.

## 5. GitHub Secrets (for included workflows)

This repo already contains deployment workflows:
- `.github/workflows/deploy-backend-azure-webapp.yml`
- `.github/workflows/deploy-frontend-azure-static-web-app.yml`

Add these repo secrets in GitHub:

### Backend workflow secrets
- `AZURE_BACKEND_APP_NAME`
- `AZURE_BACKEND_PUBLISH_PROFILE`

### Frontend workflow secrets
- `AZURE_STATIC_WEB_APPS_API_TOKEN`
- `VITE_API_URL`

## 6. Deploy

Push to `main`.

Workflows auto-trigger on path changes:
- Backend workflow for `backend/**`
- Frontend workflow for `frontend/**`

## 7. Verify End-to-End

1. Backend health:
   - `https://<api-app>.azurewebsites.net/health`
2. Open frontend URL.
3. Test:
   - Register/Login
   - Accounts/Categories/Transactions
   - Budgets/Goals/Recurring
   - Reports/Forecast/Insights

## 8. Troubleshooting

### 401/Token issues
- Check `Jwt__Key`, `Jwt__Issuer`, `Jwt__Audience` values are set and consistent.

### CORS errors
- Ensure `Cors__AllowedOrigins__0` exactly matches frontend domain (including `https://`).

### DB connection failure
- Recheck `ConnectionStrings__DefaultConnection`.
- Verify PostgreSQL firewall/public access settings.

### Backend not booting
- Check App Service Log Stream.
- Try temporarily setting `Features__EnableOpenApi=true` and hit `/openapi/v1.json` for quick API availability check.

## 9. Cost Control

- Use Burstable PostgreSQL (`B1ms`).
- Use low-cost App Service plan.
- Use Static Web Apps free tier where possible.
- Stop/delete unused resources when not needed.
