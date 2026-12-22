# Real-time from server to client: long polling

This educational demo tracks an order through `Placed → Preparing → OnTheWay → Delivered` using long polling.

Instead of asking for status on a fixed interval, the client opens a request that waits until the order changes or a timeout is reached. After receiving a response, the client immediately opens the next request.

This repository is the second implementation in the “Real-time from server to client” series. It keeps the same .NET API, Expo mobile experience, and order lifecycle as the short-polling demo so the communication techniques can be compared directly.
