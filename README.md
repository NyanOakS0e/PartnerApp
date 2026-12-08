# LevelUp

LevelUp is a .NET 10 solution for partner operations. It includes a login web app, a JWT authentication API, a distribution management service (DMS), an e-refill API, a RabbitMQ order-event pipeline with a background worker, nginx for public entry, and an internal load balancer.

The Visual Studio solution is `Eagle.slnx`.

## Projects

| Project | Role | Local HTTP | Local HTTPS |
| --- | --- | --- | --- |
| [Eagle.Web](Eagle.Web) | ASP.NET Core MVC login UI and sample message producer | http://localhost:5187 | https://localhost:7241 |
| [Eagle.Api](Eagle.Api) | Authentication API, order-event publisher, OpenAPI, and Scalar | http://localhost:5081 | https://localhost:7224 |
| [Eagle.Worker](Eagle.Worker) | Background consumer for `OrderCreated` events | — | — |
| [Eagle.Contracts](Eagle.Contracts) | Shared message contracts used by Eagle.Api and Eagle.Worker | — | — |
| [DMS](DMS) | Distribution management API for partners | http://localhost:5275 | https://localhost:7174 |
| [Erefill](Erefill) | E-refill API for partner MPIN verification | http://localhost:5128 | https://localhost:7014 |
| [nginx](nginx) | Public reverse proxy | host port 81 | — |
| [InternalLB](InternalLB) | Internal load balancer for Eagle.Api | container port 6060 | — |

`docker-compose.yml` runs the web app, three Eagle.Api replicas, DMS, E-refill, RabbitMQ, Eagle.Worker, nginx, and the internal load balancer.

## Architecture

```mermaid
flowchart LR
    browser[Browser]
    proxy[nginx reverse-proxy :81]
    web[Eagle.Web :8800]
    lb[InternalLB :6060]
    api1[Eagle.Api api1 :7070]
    api2[Eagle.Api api2 :7070]
    api3[Eagle.Api api3 :7070]
    dms[DMS :6060]
    erefill[E-refill :5050]
    rabbit[RabbitMQ :5672]
    worker[Eagle.Worker]
    sql[(SQL Server on host)]

    browser --> proxy --> web
    web --> lb
    lb --> api1
    lb --> api2
    lb --> api3
    api1 --> dms
    api2 --> dms
    api3 --> dms
    api1 --> erefill
    api2 --> erefill
    api3 --> erefill
    api1 --> rabbit
    api2 --> rabbit
    api3 --> rabbit
    rabbit --> worker
    dms --> sql
    erefill --> sql
```

- The public proxy publishes host port **81** and forwards requests to `web:8800`.
- Eagle.Web calls `Api:BaseUrl` plus `/account/login-sync` for login and `/order/test-publish-sync` for the sample producer. Compose sets the base URL to `http://internal-lb:6060/api/v1`.
- InternalLB listens on **6060** and distributes requests across `api1`, `api2`, and `api3` on port **7070**.
- Eagle.Api calls DMS at `http://dms:6060/api/v1/` and E-refill at `http://erefill:5050/api/v1/` inside Compose.
- Eagle.Api publishes `OrderCreated` events to RabbitMQ. Eagle.Worker consumes that queue.
- `frontend-network` connects the proxy, web app, and load balancer. `backend-network` connects the load balancer, Eagle.Api replicas, DMS, E-refill, RabbitMQ, and the worker.

## Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) for the Compose stack
- SQL Server with the `DMS` and `Erefill` databases
- RabbitMQ on `localhost:5672` when Eagle.Api or Eagle.Worker runs outside Compose

## Run the Docker stack

From the repository root:

```bash
docker compose up --build
```

Open http://localhost:81. The home page has phone-number and MPIN fields, plus a button that publishes a sample order event. Eagle.Web sends both requests through InternalLB to an Eagle.Api replica. The API replicas wait until RabbitMQ reports healthy.

RabbitMQ is published on the host loopback interface:

| Port | Purpose |
| --- | --- |
| 5672 | AMQP |
| 15672 | Management UI at http://127.0.0.1:15672 |

The broker user and password are `RABBITMQ_DEFAULT_USER` and `RABBITMQ_DEFAULT_PASS` in `docker-compose.yml`. The API and worker read the same values from `RabbitMQ:Username` and `RabbitMQ:Password`. Keep those values out of source control before sharing the repository.

Stop the stack with:

```bash
docker compose down
```

RabbitMQ data is stored in the `rabbitmq_data` volume.

## Run projects locally

Build the solution:

```bash
dotnet build Eagle.slnx
```

Run projects using their HTTP launch profiles:

```bash
dotnet run --project Eagle.Web
dotnet run --project Eagle.Api
dotnet run --project Eagle.Worker
dotnet run --project DMS
dotnet run --project Erefill
```

In Development, Eagle.Api serves OpenAPI and Scalar at http://localhost:5081/scalar/v1. DMS and E-refill expose OpenAPI in Development.

Eagle.Web's checked-in `Api:BaseUrl` is `http://api:7070/api/v1`, intended for a Docker network. For local runs, set it to `http://localhost:5081/api/v1` using user secrets, `Api__BaseUrl`, or a local settings file that is not committed. Eagle.Api's checked-in `ExternalApi` URLs target the local DMS and E-refill HTTP launch ports; Compose overrides them with service DNS names.

Local Eagle.Api and Eagle.Worker expect RabbitMQ at `localhost:5672`. Starting only the broker from Compose publishes that port:

```bash
docker compose up rabbitmq
```

## APIs

### Eagle.Api — `api/v1/account`

| Method | Path | Description |
| --- | --- | --- |
| POST | `/api/v1/account/login-sync` | Checks a partner phone number and MPIN, then issues a JWT |

Request body:

```json
{ "phoneNumber": "959123456", "mpin": "1234" }
```

Login first checks whether DMS has an active partner for the submitted phone number. If found, Eagle.Api asks E-refill to verify the MPIN. A successful login returns `{ "accessToken": "..." }` with a `Partner` role. Invalid credentials return 401; an unavailable or failing downstream API returns 502. The token uses `Jwt:Issuer`, `Jwt:Audience`, `Jwt:Key`, and `Jwt:ExpiresInMinutes`.

Eagle.Web calls this endpoint and returns `{ "success": true, "accessToken": "..." }` to the browser after successful authentication.

### Eagle.Api — `api/v1/order`

| Method | Path | Description |
| --- | --- | --- |
| POST | `/api/v1/order/test-publish-sync` | Publishes a sample `OrderCreated` event |

The action builds a fixed sample event (`CustomerName` is `Test Customer`, `Amount` is `50000`) with new identifiers and the current UTC time, then publishes it. A successful call returns the published event. Eagle.Web's **Test message producer** button posts to this action and shows the JSON response on the home page. A failed publish returns 502 from Eagle.Web.

### DMS — `api/v1/partners`

Partners are stored in SQL Server (`Partner` and `PartnerHierarchy`). Creating a partner runs in a serializable transaction and takes the SQL application lock `DMS:Partner:Create`, so concurrent creates do not issue the same code. The partner code is the first letter of the partner type plus a six-digit sequence, such as `A000001`. An active partner with the same MSISDN returns 409.

| Method | Path | Description |
| --- | --- | --- |
| POST | `/api/v1/partners/create-sync` | Create an active partner |
| GET | `/api/v1/partners/by-msisdn-sync/{msisdn}` | Get the latest active partner for an MSISDN |

Create body:

```json
{ "partnerType": "Agent", "partnerMsisdn": 959123456 }
```

`partnerType` is required, 1–50 characters, and must start with a letter. `partnerMsisdn` must be a positive integer. The current API and database model represent MSISDN as an integer; this limits the values that fit and does not preserve leading zeros.

### E-refill — `api/v1/partner-mpins`

E-refill queries the `PartnerMpin` table and verifies the submitted MPIN for an active partner record.

| Method | Path | Description |
| --- | --- | --- |
| POST | `/api/v1/partner-mpins/verify-sync` | Verify the MPIN associated with an MSISDN |

Request body:

```json
{ "msisdn": 959123456, "mpin": "1234" }
```

An existing active record returns `{ "isValid": true }` or `{ "isValid": false }`. If no active record exists, E-refill returns 404. The current implementation compares the supplied MPIN directly with the stored value; use an appropriate password-hashing scheme before using this for production credentials.

## Messaging

`Eagle.Contracts` defines `OrderCreatedEvent`:

| Field | Type |
| --- | --- |
| `EventId` | `Guid` |
| `OrderId` | `Guid` |
| `CustomerName` | `string` |
| `Amount` | `decimal` |
| `CreatedAt` | `DateTime` |

Eagle.Api's `RabbitMqPublisher` connects with client name `Eagle.Api.Publisher` and declares this topology on first publish:

| Item | Value |
| --- | --- |
| Exchange | `eagle.orders.exchange` (direct, durable) |
| Queue | `eagle.orders.created.queue` (durable) |
| Routing key | `order.created` |

Published messages are persistent JSON. Eagle.Worker runs `OrderCreatedConsumer` with client name `Eagle.Worker.Consumer`, declares the same topology, and consumes the queue with manual acknowledgement and a prefetch of 1. It logs each event. Failed messages are rejected without requeue. Business processing after the log line is still a placeholder.

RabbitMQ settings are `RabbitMQ:Host`, `RabbitMQ:Port`, `RabbitMQ:Username`, and `RabbitMQ:Password`. Checked-in local settings use host `localhost` and port `5672`. Compose points the API replicas and the worker at the `rabbitmq` service.

## Data and database connectivity

There are no EF migrations in the repository. The contexts map tables that already exist in SQL Server.

| Database | Used by | Tables |
| --- | --- | --- |
| `DMS` | DMS | `Partner`, `PartnerHierarchy` |
| `Erefill` | E-refill | `PartnerMpin` |

DMS and E-refill read `ConnectionStrings:DefaultConnection`. In Docker Compose, each service overrides this setting to connect to SQL Server on the Windows host through `host.docker.internal` and TCP port `14330`. Set the actual SQL Server port and credentials for your machine. The current Compose file contains local SQL credentials; do not commit real credentials. Move them to an untracked `.env` file, Docker secrets, or another secrets provider before sharing the configuration.

The Compose connection strings use SQL Server Authentication. SSMS Windows Authentication uses the Windows user's identity, which a Linux container does not automatically inherit. Linux integrated authentication requires a configured domain/Kerberos identity and ticket; see [Microsoft.Data.SqlClient authentication](https://learn.microsoft.com/en-us/sql/connect/ado-net/sql/authentication-sql-server) and [Active Directory authentication for SQL Server on Linux](https://learn.microsoft.com/en-us/sql/linux/sql-server-linux-active-directory-auth-overview).

To connect a container to SQL Server on the host, enable TCP/IP for the SQL Server instance, configure a reachable fixed port, and allow that port through the Windows Firewall. For local development, use a least-privilege SQL login and keep its password out of source control. For example, supply `ConnectionStrings__DefaultConnection` as an environment variable for each service rather than placing credentials in a committed settings file.

Eagle.Api signing settings are `Jwt:Key`, `Jwt:Issuer`, `Jwt:Audience`, and `Jwt:ExpiresInMinutes`. Inside Compose, Eagle.Api skips HTTPS redirection when `ASPNETCORE_ENVIRONMENT` is `Docker`.

## Docker images

Images are built from the repository root so each Dockerfile can copy its project:

```bash
docker build -f Eagle.Web/Dockerfile -t eagle-web:v1.0.0 .
docker build -f Eagle.Api/Dockerfile -t eagle-api:v1.0.0 .
docker build -f Eagle.Worker/Dockerfile -t eagle-worker:v1.0.0 .
docker build -f DMS/Dockerfile -t eagle-dms:v1.0.0 .
docker build -f Erefill/Dockerfile -t eagle-erefill:v1.0.0 .
docker build -f nginx/Dockerfile -t eagle-nginx:v1.0.0 .
docker build -f InternalLB/Dockerfile -t eagle-internal-lb:v1.0.0 .
```

Runtime web images use `mcr.microsoft.com/dotnet/aspnet:10.0`. Eagle.Worker uses `mcr.microsoft.com/dotnet/runtime:10.0`. The nginx images use `nginx:alpine`. RabbitMQ uses `rabbitmq:4-management`.

| Image | Container HTTP port |
| --- | --- |
| eagle-web | 8800 (`ASPNETCORE_HTTP_PORTS`) |
| eagle-api | 7070 (`ASPNETCORE_HTTP_PORTS`) |
| eagle-worker | no HTTP port; container name `eagle-worker` |
| eagle-dms | 6060 (`ASPNETCORE_HTTP_PORTS`) |
| eagle-erefill | 5050 (`ASPNETCORE_HTTP_PORTS`) |
| eagle-nginx | 80, published as host **81** |
| eagle-internal-lb | 6060 |
| rabbitmq | 5672 and 15672, published on `127.0.0.1` |

## Repository layout

```text
Eagle.slnx
docker-compose.yml
Eagle.Web/          MVC login UI and sample message producer
Eagle.Api/          JWT login API, downstream API clients, RabbitMQ publisher
Eagle.Worker/       RabbitMQ consumer
Eagle.Contracts/    Shared OrderCreatedEvent contract
DMS/                Partner API and EF models
Erefill/            Partner MPIN verification API and EF model
nginx/              Public reverse proxy
InternalLB/         API load balancer
```
