# ADR 001: Use long polling

**Status:** Accepted

## Context

The mobile app needs prompt order updates while reducing the repeated requests of two-second short polling.

## Decision

Hold an HTTP request until the order version changes or 25 seconds elapse. Return the new snapshot with `200 OK`, or an empty `204 No Content` on timeout. Reconnect immediately and cancel outstanding waits when tracking ends.

## Consequences

Updates arrive promptly and idle request volume falls. The server must maintain pending requests, handle timeouts and disconnects, and coordinate state across instances if scaled horizontally.
