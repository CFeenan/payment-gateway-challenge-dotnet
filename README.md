# Payment gateway

I built a .NET 8 API to process card payments through a bank simulator and retrieve the result by payment ID.

## Run locally

Run from the repository root with Docker, a .NET SDK compatible with `global.json`, and the .NET 8 runtime installed.

```sh
docker compose up -d
dotnet test PaymentGateway.sln
dotnet run --project src/PaymentGateway.Api
```

## Payment flow

```mermaid
sequenceDiagram
    actor Merchant
    participant API as PaymentsController
    participant Service as PaymentService
    participant Repo as PaymentsRepository
    participant Client as BankHttpService
    participant Bank as Bank simulator

    Note over Merchant,Bank: New valid payment

    Merchant->>API: POST /api/payments
    API->>API: Validate request
    API->>Service: Process payment
    opt Idempotency-Key supplied
        Service->>Repo: Reserve key
    end
    Service->>Client: Authorize payment
    Client->>Bank: POST /payments
    Bank-->>Client: Bank decision
    Client-->>Service: Authorized or Declined
    Service->>Repo: Save payment
    Service-->>API: Payment result
    API-->>Merchant: 200 with payment ID and status
```

- Invalid requests return `400`, bank unavailability returns `503`, and unexpected bank responses return `502`.
- `GET /api/payments/{id}` returns the stored payment or `404`.

## Libraries and tools

- ASP.NET Core for the API, HttpClient for bank calls, Swashbuckle for Swagger UI.
- xUnit and WebApplicationFactory for tests, Mountebank in Docker for bank integration tests.

## Code design

- API layer handles request validation and HTTP responses in `PaymentsController`.
- Service layer coordinates payment processing and retries in `PaymentService`.
- Domain layer holds the `Payment` model and `PaymentStatus`.
- Infrastructure layer handles bank calls in `BankHttpService` and in-memory storage in `PaymentsRepository`.

The service depends on interfaces for bank calls and storage, so these implementations can be replaced or stubbed in tests.

## Testing approach

I split the tests into `Unit` and `Integration` folders within the `PaymentGateway.Api.Tests` project.

- Unit tests cover card and CVV lengths, invalid fields and expiry boundaries.
- API tests use a stub bank to check retrieval, masked responses, HTTP errors and retry behaviour.
- Bank integration tests check approvals, declines and errors against the Docker simulator.

## Design decisions

- Separate API, domain and bank models keep each contract independent.
- Validate before calling the service to avoid processing invalid payments. Passing the date into validation makes expiry tests predictable.
- Store only the last four card digits and expiry date, excluding the full card number and CVV.
- Reserve retry keys atomically before authorization. Completed retries reuse the payment, while in-progress retries return `409`.
- In-memory storage keeps setup simple, but state is per instance and lost on restart.
- Bank calls time out after five seconds. Failed calls retain their retry keys to avoid duplicate authorizations, requiring recovery later.

## With more time

- Add merchant authentication, ownership checks and durable, merchant-scoped idempotency keys.
- Detect changed retry payloads, test concurrent requests and recover keys after bank failures.
- Monitor bank latency and failures in Grafana, with alerts for stuck payments.

*I used AI assistance to draft this README and review untested paths.*
