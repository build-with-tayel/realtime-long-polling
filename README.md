# Real-time from server to client: long polling

This educational demo tracks an order through `Placed → Preparing → OnTheWay → Delivered` using long polling.

Instead of asking for status on a fixed interval, the client opens a request that waits until the order changes or a timeout is reached. After receiving a response, the client immediately opens the next request.

This repository is the second implementation in the “Real-time from server to client” series. It keeps the same .NET API, Expo mobile experience, and order lifecycle as the short-polling demo so the communication techniques can be compared directly.

## Infrastructure

The `infra/` directory defines isolated Azure dev, staging, and prod environments using Bicep. Each includes a Linux App Service on a single B1 instance with Always On, a health check, workspace-based Application Insights, and Log Analytics. The single instance keeps the in-memory order store and waiter registry together. The 25-second long-poll timeout fits within the approximately 240-second Linux App Service request limit.

The .NET 11 runtime setting is parameterized. Confirm its availability in the target region before provisioning.

Infrastructure validation runs in GitHub Actions for changes targeting dev, staging, and prod. Automatic environment deployment is disabled.

To preview staging with an authenticated Azure CLI:

```bash
az deployment sub what-if --location eastus2 --parameters infra/staging.bicepparam
```

See [App Service request timeouts](https://learn.microsoft.com/en-us/troubleshoot/azure/app-service/web-request-times-out-app-service) and [Bicep what-if](https://learn.microsoft.com/en-us/azure/azure-resource-manager/bicep/deploy-what-if).
