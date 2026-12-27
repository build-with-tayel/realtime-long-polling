# Real-time from server to client: long polling

This educational demo tracks an order through `Placed → Preparing → OnTheWay → Delivered` using long polling.

Long polling is a client-server communication pattern where the client sends a standard HTTP request and the server holds it open until new data becomes available or a timeout occurs. As soon as the client receives the response, it immediately opens the next request. This provides near-real-time updates over ordinary HTTP.

This repository is the second implementation in the “Real-time from server to client” series. It keeps the same .NET API, Expo mobile experience, and order lifecycle as the short-polling demo so the communication techniques can be compared directly.

## Real-time series

Follow the same order-tracking demo across eight techniques.

- [01 · Short polling](https://github.com/build-with-tayel/realtime-short-polling/blob/dev/README.md)
- **02 · Long polling (current)**
- [03 · Server-Sent Events](https://github.com/build-with-tayel/realtime-sse/blob/dev/README.md)
- [04 · WebSockets](https://github.com/build-with-tayel/realtime-websockets/blob/dev/README.md)
- [05 · SignalR](https://github.com/build-with-tayel/realtime-signalr/blob/dev/README.md)
- [06 · Azure Web PubSub](https://github.com/build-with-tayel/realtime-managed-pubsub/blob/dev/README.md)
- [07 · gRPC streaming](https://github.com/build-with-tayel/realtime-gRPC/blob/dev/README.md)
- [08 · WebTransport](https://github.com/build-with-tayel/realtime-web-transport/blob/dev/README.md)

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

## Run the demo locally

### Prerequisites

- .NET SDK 11.0.101 or a compatible 11.0 patch
- Node.js 24 and npm
- Expo Go on a compatible device or simulator, or a local development build

### 1. Start the backend

From the repository root:

```bash
dotnet run --project apps/backend/OrderTracker.csproj
```

Open [health](http://localhost:5062/health) and [Swagger](http://localhost:5062/swagger).

### 2. Start the mobile app

```bash
cd apps/mobile
cp .env.example .env.local
npm ci
npx expo start
```

Set `EXPO_PUBLIC_API_URL` in `.env.local` to the address your device can reach before starting Expo.

| Client | API URL |
|---|---|
| iOS simulator | `http://localhost:5062` |
| Android emulator | `http://10.0.2.2:5062` |
| Physical device | `http://<computer-LAN-IP>:5062` |

For a physical device, start the API with `dotnet run --project apps/backend/OrderTracker.csproj --urls http://0.0.0.0:5062` and use the same trusted local network.

### 3. Track an order

1. Tap **Create order**. The card starts at Placed, version 0, and **Waits sent** increases.
2. Leave it unchanged for at least 25 seconds. **Timeouts** increases by one and the client immediately sends another wait.
3. In Swagger, execute `POST /orders/{id}/advance` with the mobile card's ID.
4. Watch the status, version, progress bar and **Updates** counter change as the held request completes.
5. Advance twice more to reach Delivered. Waits for that order stop.

### 4. Observe the HTTP behavior with curl

Create a separate demo order and copy the returned ID:

```bash
curl -fsS -X POST http://localhost:5062/orders
```

Replace `ORD-0001` below with that ID and run this in one terminal:

```bash
curl -i --max-time 35 'http://localhost:5062/orders/ORD-0001/wait?afterVersion=0'
```

Before the timeout, advance the order from another terminal:

```bash
curl -fsS -X POST http://localhost:5062/orders/ORD-0001/advance
```

The first terminal receives `200 OK` with Preparing, version 1. Now wait again with the new version and leave the order unchanged:

```bash
curl -i --max-time 35 'http://localhost:5062/orders/ORD-0001/wait?afterVersion=1'
```

After approximately 25 seconds the response is `204 No Content`. Repeat the command and press Ctrl+C while it is pending to observe cancellation in the backend logs.

### 5. Stop the demo

Press Ctrl+C in the Expo and backend terminals when finished.

## Video recording

Show the mobile simulator, Swagger and backend logs together.

1. Create an order and show the pending wait.
2. Keep the order unchanged for 25 seconds so viewers can see a timeout and immediate reconnection.
3. Advance the order in Swagger and show the immediate mobile progress update.
4. Advance to Delivered and show that the counters stop increasing for that order.
5. Compare the number of requests with the two-second short-polling demo.

## Trade-offs

### Pros

| Advantage | What it means |
|---|---|
| Near-real-time updates | A pending request completes when the server observes a new version, subject to network and processing latency. There is no fixed polling interval to wait through before receiving the change. |
| Fewer idle requests | The server responds with a new snapshot on change or an empty response at the timeout. The demo uses a 25-second wait, substantially reducing unchanged requests. |
| Broad compatibility | Uses ordinary HTTP/HTTPS requests and responses, which are supported by browsers, mobile clients and most network intermediaries. |
| Simple client/server model | A version-aware wait endpoint can be added incrementally to an existing REST API. The client can continue using ordinary HTTP for create and advance commands. |

### Cons

| Disadvantage | What it means |
|---|---|
| Connection and resource pressure | Many active orders can require thousands of pending requests, sockets, cancellation registrations and waiter objects. The demo uses asynchronous waiting, so an idle request does not occupy a dedicated worker thread, but it still consumes resources. |
| Timeout and reconnect churn | Client, proxy, CDN and load-balancer timeouts can end a held request early. Reopening the request adds HTTP overhead and can create a brief interval between successive waits. The server wait duration should fit within the shortest relevant timeout. |
| Per-update HTTP overhead | Every update completes a request/response cycle. Frequent updates cause frequent new requests with routing, headers and potentially authentication overhead. Persistent streaming and WebSocket connections amortize that work across updates. |
| Ordering and recovery | Clients need a cursor, version or sequence ID to recover from interruptions and handle duplicate or stale responses. The demo uses `afterVersion` and returns the current snapshot; a durable event history is needed when every intermediate change must be replayed. |
| Limited directionality and fan-out | The pending request delivers server-to-client updates. Client commands use separate HTTP requests. Broadcasting across multiple server instances requires shared state and distributed notification or pub/sub routing. |

### Idle request volume versus held connections

Assuming an unchanged order, prompt responses and immediate renewal after each timeout, compare the configured two-second short polling and 25-second long polling intervals.

| Metric | Short polling (2 seconds) | Long polling (25 seconds) |
|---|---:|---:|
| Requests per minute per unchanged order | 30 | About 2.4 |
| Requests per second for 1,000 clients tracking one order each | 500 | About 40 |
| Pending requests while orders are unchanged | Brief, subject to request duration | About 1,000 |
| Update detection | Next poll | Pending wait completes on change |

The long-polling demo produces approximately **92% fewer idle requests** under these assumptions. The connection and waiter resources remain allocated while the requests are pending. Updates and early disconnects increase the renewal rate.

The mobile counters show waits sent, timeouts and updates. For a single order that stays unchanged through one timeout and then advances three times to Delivered, expect four waits sent, one timeout and three updates if each advance completes a separate wait. In the backend logs, active waits should return to zero after delivery or cancellation.

Successful updates and timeouts trigger immediate renewal. Network failures surface an error in the mobile demo; a production client should add bounded retries and backoff.

### When to use long polling

- Moderate-frequency notifications and approval queues.
- Background job updates that need prompt delivery with fewer idle requests.
- Existing REST applications that need near-real-time server updates.
- Environments where persistent streaming responses or WebSocket upgrades are unavailable but held HTTP requests are supported.

For continuous one-way server updates, consider [Server-Sent Events](https://github.com/build-with-tayel/realtime-sse/blob/dev/README.md). For frequent two-way communication, consider [WebSockets](https://github.com/build-with-tayel/realtime-websockets/blob/dev/README.md).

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
