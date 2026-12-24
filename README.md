# Real-time from server to client: long polling

This educational demo tracks an order through `Placed → Preparing → OnTheWay → Delivered` using long polling.

Instead of asking for status on a fixed interval, the client opens a request that waits until the order changes or a timeout is reached. After receiving a response, the client immediately opens the next request.

This repository is the second implementation in the “Real-time from server to client” series. It keeps the same .NET API, Expo mobile experience, and order lifecycle as the short-polling demo so the communication techniques can be compared directly.

## How long polling works

The mobile app remembers the latest order version and sends it to the wait endpoint. The server holds a request while the version is unchanged, then returns the updated order as soon as it advances. After 25 seconds without a change, the server returns an empty `204 No Content`. The client opens another wait immediately in either case and stops at Delivered.

```mermaid
sequenceDiagram
    participant App as Expo mobile app
    participant API as .NET API
    participant Admin as Demo operator
    App->>API: POST /orders
    API-->>App: Placed, version 0
    App->>API: GET /orders/id/wait?afterVersion=0
    Note over API: Hold request
    Admin->>API: POST /orders/id/advance
    API-->>Admin: Preparing, version 1
    API-->>App: 200 Preparing, version 1
    App->>API: GET /orders/id/wait?afterVersion=1
    Note over API: No change for 25 seconds
    API-->>App: 204 No Content
    App->>API: GET /orders/id/wait?afterVersion=1
```

## Infrastructure

The `infra/` directory defines isolated Azure dev, staging, and prod environments using Bicep. Each includes a Linux App Service on a single B1 instance with Always On, a health check, workspace-based Application Insights, and Log Analytics. The single instance keeps the in-memory order store and waiter registry together. The 25-second long-poll timeout fits within the approximately 240-second Linux App Service request limit.

The .NET 11 runtime setting is parameterized. Confirm its availability in the target region before provisioning.

Infrastructure validation runs in GitHub Actions for changes targeting dev, staging, and prod. Automatic environment deployment is disabled.

## CI and deployment

Pull requests targeting dev, staging and prod validate Conventional Commit titles, descriptions, promotion order, backend formatting/build/tests, mobile lint/type checking and iOS/Android bundles, dependency advisories and Bicep compilation.

The reusable deployment workflow defines Azure OIDC login, infrastructure preview and provisioning, backend publish and API smoke checks. Its three environment callers use the `.yml.disabled` suffix. To enable cloud deployment later, configure GitHub environments named `dev`, `staging` and `prod`, with the appropriate branch restrictions and approvals. Create a Microsoft Entra application or managed identity with a federated credential for each environment, using subject `repo:build-with-tayel/realtime-long-polling:environment:<environment>`, issuer `https://token.actions.githubusercontent.com` and audience `api://AzureADTokenExchange`. Grant the identity the Azure permissions required for subscription-scoped resource provisioning and App Service publishing.

Set the GitHub environment variables `AZURE_CLIENT_ID`, `AZURE_TENANT_ID` and `AZURE_SUBSCRIPTION_ID`. Once the Azure setup is verified, set the repository variable `ENABLE_AZURE_DEPLOYMENT` to `true` and rename the intended caller to `.yml`.

See [Azure OIDC setup](https://learn.microsoft.com/azure/developer/github/connect-from-azure-openid-connect) for the federation and role assignment steps.

The smoke script checks health, environment-specific Swagger availability, an update delivered through a pending wait, and an empty timeout response. Run it against a local Development API with:

```bash
bash scripts/smoke-api.sh http://localhost:5062 dev
```

To preview staging with an authenticated Azure CLI:

```bash
az deployment sub what-if --location eastus2 --parameters infra/staging.bicepparam
```

See [App Service request timeouts](https://learn.microsoft.com/en-us/troubleshoot/azure/app-service/web-request-times-out-app-service) and [Bicep what-if](https://learn.microsoft.com/en-us/azure/azure-resource-manager/bicep/deploy-what-if).
