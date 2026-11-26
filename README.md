# Payment gateway

An ASP.NET Core API for authorizing card payments through the supplied bank simulator and retrieving the result by payment ID.

## Run locally

Start Docker and use a .NET SDK compatible with `global.json` and the .NET 8 ASP.NET Core runtime. From the solution directory, run:

```sh
docker compose up -d
dotnet test PaymentGateway.sln
dotnet run --project src/PaymentGateway.Api
```

## Design decisions

- `POST /api/payments` validates the request before contacting the bank. Amounts are integers in minor currency units. The expiry month must be later than the current UTC month.
- An authorization or decline is a completed bank decision. Both return HTTP 200 with a payment ID and status. Invalid input returns 400. An unavailable bank returns 503, and an unexpected bank response returns 502.
- `GET /api/payments/{id}` returns the stored result or 404 for an unknown ID. The in-memory repository stores only the last four card digits and omits the CVV. Payments are lost on restart. Retrieval currently uses the payment ID alone.
- A merchant can send an optional `Idempotency-Key` header. The first request reserves the key before calling the bank. A retry with a completed key returns the original payment, and a retry while the key is in progress returns 409. Keys are process-local and the gateway does not compare retry payloads.
- A bank timeout can leave the outcome unknown. The gateway keeps the reservation and makes no automatic retry. A production implementation would need durable storage and a way to reconcile the outcome with the bank.
