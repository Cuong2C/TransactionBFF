# Partner Integration BFF

.NET 8 BFF: accept a partner transaction, verify the partner, queue it for legacy, return **202 Accepted**.

## Architectural choices

**One API project**, not several class libraries. The assignment is small; extra projects would hide the flow. Folders still separate **Application** (orchestration + interfaces) from **Infrastructure** (HttpClient, RabbitMQ, JWT) so the use case can be tested with mocks.

**Generic `IMessagePublisher`.** Publish is `PublishAsync<T>(message, queueName)`.

**JWT Bearer** on `POST /transactions` (demo token endpoint). `partnerId` in the token must match the body so a client cannot submit another partner’s id. 

**No database / outbox.** Persistence is out of scope. Direct RabbitMQ publish is enough for the challenge; dual-write reliability would be a later production step.

**Timeout:** ~30% of dummy verify calls **wait longer than the HttpClient timeout** (15s vs 3s) instead of `throw TimeoutException`. A throw becomes HTTP 500 immediately; only waiting makes the BFF client time out and hit the retry pipeline. Calling the mock directly still returns 200 after the wait.

## Run

```bash
docker compose up --build
```

- API: http://localhost:8080
- RabbitMQ UI: http://localhost:15672 (`partner` / `partner`)

Code or `appsettings.json` change → `docker compose up --build` again.

1. `POST /api/v1/auth/token` — `{ "clientId": "partner-application", "clientSecret": "super secret", "partnerId": "P-1001" }`
2. `POST /api/v1/partner/transactions` — `Authorization: Bearer <token>`, body `partnerId` must match the token.
3. `GET api/internal/partners/{partnerId}/verify`


```bash
dotnet test tests/PartnerIntegration.Tests/PartnerIntegration.Tests.csproj
```
