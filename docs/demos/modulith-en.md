# Modulith Demo

`src/Demos/Modulith` demonstrates three business modules running in one host and process, using one database provider and a shared MariaDB database.

```plaintext
                              MODULITH ARCHITECTURE

┌──────────────────────────────┐       ┌────────────────────────────────┐
│      Adnc.Modulith.Host      │       │    Adnc.Modulith.Migrations    │
└───────────────┬──────────────┘       └────────────────────────────────┘
                │
                ▼
┌──────────────────────────────────────────────────────────────────────────────┐
│                              BUSINESS MODULES                                │
│                                                                              │
│    ┌────────────────────┐  ┌────────────────────┐  ┌────────────────────┐    │
│    │      CUSTOMER      │  │      ORDERING      │  │       CATALOG      │    │
│    ├────────────────────┤  ├────────────────────┤  ├────────────────────┤    │
│    │ Application        │  │ Application        │  │ Application        │    │
│    │ Application.Contracts│ │Application.Contracts││ Application.Contracts│  │
│    │ Repository         │  │ Repository         │  │ Repository         │    │
│    └────────────────────┘  └────────────────────┘  └────────────────────┘    │
│                                                                              │
└───────────────────────────────────┬──────────────────────────────────────────┘
                                    │
                                    ▼
┌──────────────────────────────────────────────────────────────────────────────┐
│                              SHARED SERVICES                                 │
│                                                                              │
│  Adnc.Shared.WebApi                                                          │
│  Adnc.Shared.Application                                                     │
│  Adnc.Shared.Application.Contracts                                           │
│  Adnc.Shared.Repository                                                      │
│  Adnc.Shared                                                                 │                             
└──────────────────────────────────────────────────────────────────────────────┘
```
## Modules and boundaries

- `Customer` owns customer data, balances, and refunds.
- `Catalog` owns products and stock.
- `Ordering` owns orders and their state transitions.

The host references module contracts and startup entry points. Application services do not reference another module's repositories or entities. Cross-module reads use facades; cross-module writes use events. Architecture tests enforce these boundaries.

All modules share one `AdncDbContext`. Tables use the `mod_<module>_<entity>` prefix, and the `Migrations` project is the single place for database migrations.

## Order saga

`CreateAsync` reads customer and catalog snapshots, records the order's price and amount, then publishes `OrderSubmittedEvent`. Customer and Catalog process the event independently and publish confirmation or failure events.

| Outcome | Order state |
| --- | --- |
| Both debit and stock confirmations received | `Completed` |
| A failure requires reversing a successful operation | `Compensating`, then `Compensated` after compensation completes |
| An operation fails and no compensation is needed | `Failed` |

Query an order with `GET /api/ordering/orders/{id}`. The response includes failure reasons and the most recently processed event. Duplicate event delivery and compensation side effects are handled idempotently; subscriber failures roll back and are retried by CAP.

## Interactive UI

The Host root path (`/`) serves a lightweight English UI for creating customers, recharging balances, creating products, and submitting orders. It refreshes balances and stock and polls order progress. If stock appears insufficient and the customer has enough balance, the UI still allows submission so the compensation flow can be observed; Catalog performs the final stock check. An insufficient customer balance is rejected before order creation. Creating a product with zero stock demonstrates the refund compensation path.

The CAP dashboard is available at `/host/modulith/cap`.

## Run locally

Follow the separate [Modulith Quick Start](../modulith/quickstart-en) for local prerequisites and run commands.

## Build and architecture test

From the repository root:

```powershell
dotnet build src/Adnc.Modulith.sln
dotnet test tests/Modulith.Architecture/Adnc.Modulith.ArchitectureTests.csproj
```

### MariaDB acceptance tests

Set `ADNC_MODULITH_TEST_CONNECTION_STRING` to a dedicated MariaDB account and connection string for a database whose name begins with `adnc_modulith_test_`, then run:

```powershell
dotnet test tests/Modulith.Acceptance/Adnc.Modulith.AcceptanceTests.csproj -v minimal
```

The fixture creates a randomly named temporary database, applies migrations, and drops that temporary database when finished. This is separate from the development database initialized above. It refuses database names without the required prefix; do not point this test at a development database. The test account needs database create/drop privileges and permission to read `information_schema.innodb_trx`.

## Troubleshooting and recovery

- Check the health-check endpoint configured by `HealthCheckUrl` for MariaDB, Redis, and RabbitMQ before investigating order progress.
- Use `LastEventId` and `X-Correlation-Id` to locate the corresponding logs.
- CAP retries subscriber failures after their database transaction rolls back.
- Event delivery is deduplicated by `(EventId, TrackerName)`; refunds and stock restoration are additionally idempotent by `OrderId`.
- An order stays `Compensating` until compensation completes. Late events must not move a compensated order back to `Completed` or `Failed`.

For the Chinese guide, see [Modulith Demo（中文）](modulith-zh). For the microservices example, see [Microservices Demo](microservices-en).
