# LevelUp

LevelUp is a .NET 10 solution for partner operations. It includes a login web app, a JWT authentication API, a distribution management API, and an e-refill API, plus nginx for public entry and internal load balancing.

The Visual Studio solution is `Eagle.slnx`.

## Projects

| Project | Role | Local HTTP | Local HTTPS |
| --- | --- | --- | --- |
| [Eagle.Web](Eagle.Web) | ASP.NET Core MVC login UI | http://localhost:5187 | https://localhost:7241 |
| [Eagle.Api](Eagle.Api) | Authentication API (JWT, OpenAPI, Scalar) | http://localhost:5081 | https://localhost:7224 |
| [DMS](DMS) | Distribution management API for partners | http://localhost:5275 | https://localhost:7174 |
| [Erefill](Erefill) | E-refill API (partner MPIN data model) | http://localhost:5128 | https://localhost:7014 |
| [nginx](nginx) | Public reverse proxy | host port 81 | — |
| [InternalLB](InternalLB) | Internal load balancer for Eagle.Api | container port 6060 | — |

`docker-compose.yml` runs the web app, three copies of Eagle.Api, the public proxy, and the internal load balancer. DMS and Erefill have Dockerfiles and run on their own; they are not part of that compose file yet.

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
    dms[DMS]
    erefill[Erefill]
    sql[(SQL Server)]

    browser --> proxy --> web
    web --> lb
    lb --> api1
    lb --> api2
    lb --> api3
    dms --> sql
    erefill --> sql
```

- The public proxy listens on host port **81** and forwards `/` to `web:8800`.
- Eagle.Web posts logins to `Api:BaseUrl` plus `/account/login`. Compose sets that base URL to `http://internal-lb:6060/api/v1`.
- InternalLB listens on **6060** and round-robins requests across `api1`, `api2`, and `api3` on port **7070**.
- Two Docker networks keep the split: `frontend-network` (proxy, web, load balancer) and `backend-network` (load balancer and API replicas).

## Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) for the compose stack
- SQL Server for DMS and Erefill (databases `DMS` and `Erefill`)

## Run the web stack with Docker

From the repository root:

```bash
docker compose up --build
```

Open http://localhost:81. The home page is a login form. It posts to Eagle.Web, which calls Eagle.Api through the internal load balancer.

Stop the stack with `docker compose down`.

## Run a project locally

Build everything:

```bash
dotnet build Eagle.slnx
```

Run one project (the HTTP profile is the default):

```bash
dotnet run --project Eagle.Web
dotnet run --project Eagle.Api
dotnet run --project DMS
dotnet run --project Erefill
```

In Development, Eagle.Api serves OpenAPI and Scalar. The HTTP launch profile opens Scalar at http://localhost:5081/scalar/v1. DMS and Erefill expose OpenAPI in Development as well.

Eagle.Web’s checked-in `Api:BaseUrl` is `http://api:7070/api/v1`, which matches the Docker network. For a local API, set `Api:BaseUrl` to `http://localhost:5081/api/v1` (user secrets, environment variable `Api__BaseUrl`, or a local settings file that is not committed).

## APIs

### Eagle.Api — `api/v1/account`

| Method | Path | Description |
| --- | --- | --- |
| POST | `/api/v1/account/login` | Issues a JWT access token |

Request body:

```json
{ "username": "admin", "password": "password" }
```

The current login accepts that fixed pair and returns `{ "accessToken": "..." }` with an `Admin` role. Any other credentials return 401. The token uses the `Jwt` settings (issuer, audience, signing key, and `ExpiresInMinutes`). The response also logs the machine name of the API instance that handled the request, which is useful when several replicas are running.

Eagle.Web’s login action calls this endpoint and returns `{ "success": true, "accessToken": "..." }` to the browser.

### DMS — `api/partners`

Partners are stored in SQL Server (`Partner` and `PartnerHierarchy`). Creating a partner runs inside a serializable transaction and takes a SQL application lock (`DMS:Partner:Create`) so concurrent creates do not issue the same code. The partner code is the first letter of the partner type plus a six-digit sequence (`A000001`). An active partner with the same MSISDN returns 409.

| Method | Path | Description |
| --- | --- | --- |
| POST | `/api/partners/create-sync` | Create an active partner |
| GET | `/api/partners/by-msisdn-sync/{msisdn}` | Get the latest active partner for an MSISDN |

Create body:

```json
{ "partnerType": "Agent", "partnerMsisdn": 959123456 }
```

`partnerType` is required, 1–50 characters, and must start with a letter. `partnerMsisdn` must be a positive integer.

### Erefill

Erefill is an ASP.NET Core Web API with an Entity Framework model for the `PartnerMpin` table (`Id`, `Guid`, `PartnerMsisdn`, `Mpin`, audit columns, `IsActive`). The `Controllers` folder is still empty, so there are no application endpoints yet. OpenAPI is mapped in Development.

## Data

There are no EF migrations in the repository. The contexts map tables that already exist in SQL Server.

| Database | Used by | Tables |
| --- | --- | --- |
| `DMS` | DMS | `Partner`, `PartnerHierarchy` |
| `Erefill` | Erefill, Eagle.Api models | `PartnerMpin`, `SystemUser` |

DMS reads `ConnectionStrings:DefaultConnection`. Erefill’s `appsettings.json` defines the same key. Eagle.Api defines `ConnectionStrings:Erefill`. Some scaffolded contexts also contain a connection string in `OnConfiguring`; prefer configuration, user secrets, or environment variables for local machines.

Keep passwords and JWT signing keys out of source control. Use [user secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets) or environment variables:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=DMS;Trusted_Connection=True;TrustServerCertificate=True;" --project DMS
```

Eagle.Api JWT keys: `Jwt:Key`, `Jwt:Issuer`, `Jwt:Audience`, `Jwt:ExpiresInMinutes`.

## Docker images

Images are built from the repository root so each Dockerfile can copy its project:

```bash
docker build -f Eagle.Web/Dockerfile -t eagle-web:v1.0.0 .
docker build -f Eagle.Api/Dockerfile -t eagle-api:v1.0.0 .
docker build -f DMS/Dockerfile -t dms:v1.0.0 .
docker build -f Erefill/Dockerfile -t erefill:v1.0.0 .
docker build -f nginx/Dockerfile -t eagle-nginx:v1.0.0 .
docker build -f InternalLB/Dockerfile -t eagle-internal-lb:v1.0.0 .
```

Runtime images use `mcr.microsoft.com/dotnet/aspnet:10.0`. The nginx images use `nginx:alpine`.

| Image | Container HTTP port |
| --- | --- |
| eagle-web | 8800 (`ASPNETCORE_HTTP_PORTS`) |
| eagle-api | 7070 (`ASPNETCORE_HTTP_PORTS`) |
| eagle-nginx | 80, published as host **81** |
| eagle-internal-lb | 6060 |
| dms / erefill Dockerfiles | 6060 exposed |

## Repository layout

```text
Eagle.slnx
docker-compose.yml
Eagle.Web/          MVC login UI
Eagle.Api/          JWT login API
DMS/                Partner API and EF models
Erefill/            Partner MPIN model and API host
nginx/              Public reverse proxy
InternalLB/         API load balancer
```
