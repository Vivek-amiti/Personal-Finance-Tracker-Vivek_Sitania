# Azure Deployment Guide

This project is prepared for:
- Backend API: **Azure App Service (Linux, .NET 9)**
- Frontend SPA: **Azure Static Web Apps**
- Database: **Azure Database for PostgreSQL** (or another reachable PostgreSQL instance)

## 1. Create Azure Resources

1. Create a PostgreSQL database and allow network access from your backend app.
2. Create an App Service (Linux, .NET 9) for the backend API.
3. Create a Static Web App for the frontend.

## 2. Configure Backend App Settings (Azure Portal)

In your backend App Service, set:

- `ASPNETCORE_ENVIRONMENT=Production`
- `ConnectionStrings__DefaultConnection=<your_postgres_connection_string>`
- `Jwt__Key=<long_random_secret_min_32_chars>`
- `Jwt__Issuer=PersonalFinanceTracker.Api`
- `Jwt__Audience=PersonalFinanceTracker.Client`
- `Jwt__AccessTokenMinutes=60`
- `Jwt__RefreshTokenDays=7`
- `Cors__AllowedOrigins__0=https://<your-static-web-app-domain>`
- `Features__EnableOpenApi=false`
- `Features__ApplyMigrationsOnStartup=false`
- `Features__ForceHttpsRedirection=true`

Optional:
- If you want migrations to run at startup once, set `Features__ApplyMigrationsOnStartup=true`, deploy, verify, then set it back to `false`.

## 3. Configure GitHub Secrets

Set repository secrets:

### Backend workflow
- `AZURE_BACKEND_APP_NAME`
- `AZURE_BACKEND_PUBLISH_PROFILE`

### Frontend workflow
- `AZURE_STATIC_WEB_APPS_API_TOKEN`
- `VITE_API_URL` (example: `https://<backend-app-name>.azurewebsites.net/api`)

## 4. GitHub Actions Workflows

Included workflows:

- `.github/workflows/deploy-backend-azure-webapp.yml`
- `.github/workflows/deploy-frontend-azure-static-web-app.yml`

They trigger automatically on push to `main` when backend/frontend files change.

## 5. Post-Deploy Verification

1. Backend health endpoint:
   - `GET https://<backend-app-name>.azurewebsites.net/health`
2. Open frontend app URL.
3. Test auth + key flows:
   - signup/login
   - transactions
   - budgets/goals/recurring
   - reports/forecast/insights

## 6. Notes

- Frontend includes SPA fallback config in `frontend/staticwebapp.config.json`.
- Backend CORS is origin-driven from `Cors:AllowedOrigins` configuration.
- Keep all secrets in Azure/App Settings and GitHub Secrets, not in repo files.
