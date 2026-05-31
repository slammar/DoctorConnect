# DoctorConnect — Azure DevOps Variable Groups

All variables are configured in **Pipelines → Library** in Azure DevOps.
Secret variables are marked with 🔒 — they are stored encrypted and not logged.

---

## DoctorConnect-Common  (non-secret)

| Variable | Example | Notes |
|---|---|---|
| `ACR_NAME` | `doctorconnectacr` | Azure Container Registry name (without `.azurecr.io`) |
| `DOCKER_SERVICE_CONNECTION` | `acr-service-connection` | Service connection to ACR |
| `AZURE_SERVICE_CONNECTION` | `azure-prod-service-connection` | Service connection with Contributor on the resource groups |
| `AZURE_CONTAINER_APPS_DOMAIN` | `niceocean-12345.westeurope.azurecontainerapps.io` | FQDN suffix from Container Apps environment |
| `STAGING_API_HOSTNAME` | `doctorconnect-api-staging.niceocean-…` | Full hostname without protocol |

---

## DoctorConnect-Secrets  (all 🔒)

| Variable | Notes |
|---|---|
| — | (No shared secrets — environment-specific groups below) |

---

## DoctorConnect-Staging  (linked to staging pipeline stages)

| Variable | 🔒 | Notes |
|---|---|---|
| `STAGING_RESOURCE_GROUP` | | Azure Resource Group for staging |
| `STAGING_STATIC_WEB_APP_NAME` | | Azure Static Web App name |
| `STAGING_STATIC_WEB_APP_TOKEN` | 🔒 | Deployment token from Static Web App |
| `STAGING_SQL_CONNECTION_STRING` | 🔒 | Full ADO.NET connection string (staging DB) |

---

## DoctorConnect-Production  (linked to production pipeline stage)

| Variable | 🔒 | Notes |
|---|---|---|
| `PROD_RESOURCE_GROUP` | | Azure Resource Group for production |
| `PROD_STATIC_WEB_APP_NAME` | | Azure Static Web App name |
| `PROD_STATIC_WEB_APP_TOKEN` | 🔒 | Deployment token from Static Web App |
| `PROD_SQL_CONNECTION_STRING` | 🔒 | Full ADO.NET connection string (prod DB) |

---

## Azure Container Apps — Secrets (configured via `az containerapp secret set`)

These are **NOT** Azure DevOps variables. They are stored in Container Apps itself
and referenced in the pipeline via `secretref:` so they never touch pipeline logs.

```bash
az containerapp secret set \
  --name doctorconnect-api \
  --resource-group <RG> \
  --secrets \
    sql-connection-string="<ADO.NET connection string>" \
    redis-connection-string="<redis connection string>" \
    jwt-secret-key="<your 64-char+ random key>"
```

---

## Azure DevOps Environments — Approval Gates

| Environment | Approval | Timeout |
|---|---|---|
| `doctorconnect-staging` | None (auto) | 30 min |
| `doctorconnect-production` | **Required** — at least 1 approver from group `DoctorConnect-Release-Managers` | 4 hours |

Configure approval gates in **Pipelines → Environments → Approvals and checks**.
