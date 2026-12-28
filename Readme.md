# Yrki.IoT

Yrki.IoT is an IoT platform for receiving, decoding, storing, and visualizing sensor data.

The solution focuses on wireless M-Bus payloads transported through MQTT, with a .NET backend, a React frontend, and PostgreSQL/TimescaleDB for time-series storage. It supports sensor and gateway tracking, live updates through SignalR, location management, encryption key handling, forecast (Prophet), 3D building views, drive-by gateway mapping, and historical sensor charts with automatic data aggregation.

## Features

- Receives and decodes raw wMBus payloads (Lansen, Axioma meters)
- Stores raw payloads and parsed sensor readings in TimescaleDB
- Automatic data aggregation: raw (7 days) -> 5-min (6 months) -> 1-hour (forever)
- Tracks gateways and sensor-to-gateway contact history
- Live sensor updates via SignalR
- Sensor forecast with Prophet ML service
- Map view with sensor and gateway positions
- Drive-by gateway mapping with GPS tracking
- 3D BIM building views with sensor placement
- Location management with hierarchical grouping
- Encryption key management for encrypted wMBus devices
- Magic-link email authentication (Azure Communication Services)
- Data import and export
- Geo-aware simulator for demo data

## Tech stack

- Backend: .NET 11, ASP.NET Core, EF Core, MassTransit, SignalR
- Frontend: React 19, TypeScript, Vite, MUI, Recharts
- Database: PostgreSQL 17 with TimescaleDB (compression, continuous aggregates, retention)
- Messaging: RabbitMQ
- Ingestion: MQTT via Mosquitto
- Forecast: Prophet (Python, served via FastAPI)
- Reverse proxy: Caddy (production, automatic HTTPS)

## Repository layout

```text
.
├── docker-compose.yml           # Local development
├── docker-compose.prod.yml      # Production
├── Caddyfile                    # Caddy reverse proxy config
├── deploy.sh                    # Deploy to production server
├── start.sh                     # Full local startup (test + build + run)
├── start-backend.sh             # Backend + infra only
├── start-infrastructure.sh      # Postgres + RabbitMQ only
├── .env.prod.example            # Production environment template
├── provisioning/                # Hetzner Cloud provisioning scripts
├── src/
│   ├── backend/
│   │   ├── Api/                 # HTTP API, auth, SignalR hub, migrations
│   │   ├── Core/                # Domain models, EF Core, feature handlers
│   │   ├── Contracts/           # Shared message and response contracts
│   │   ├── Service/             # Background ingestion/parsing service
│   │   ├── Simulator/           # Geo-aware simulator
│   │   └── tests/               # Backend unit tests
│   ├── frontend/                # React web UI
│   └── prophet/                 # Prophet forecast service (Python)
└── volumes/                     # Docker volume mounts (local dev)
```

## Prerequisites

- Docker and Docker Compose
- .NET SDK 11.x (for running backend outside Docker)
- Node.js 20+ and npm (for running frontend outside Docker)
- NuGet config with access to the `yrki` GitHub package feed (`~/.nuget/NuGet/NuGet.Config`)

## Quick start

### Full stack with Docker (recommended)

```bash
./start.sh
```

This runs all backend and frontend tests, builds the frontend, and starts all services. Once running:

| Service        | URL / Address                   |
|----------------|---------------------------------|
| Frontend       | http://localhost:8080            |
| API            | http://localhost:8081            |
| Swagger        | http://localhost:8081/swagger    |
| PostgreSQL     | localhost:5432                   |
| RabbitMQ AMQP  | localhost:5672                   |
| RabbitMQ UI    | http://localhost:15672           |
| Mosquitto MQTT | localhost:1883                   |
| Prophet        | http://localhost:8090            |

Default credentials: PostgreSQL `postgres`/`postgres`, RabbitMQ `guest`/`guest`.

### Backend + infrastructure only

Use this when developing the frontend locally with Vite:

```bash
./start-backend.sh        # Starts Postgres, RabbitMQ, API, Service
cd src/frontend && npm run dev   # Frontend on http://localhost:5173
```

### Infrastructure only

```bash
./start-infrastructure.sh   # Starts Postgres and RabbitMQ
```

Then run backend and frontend locally:

```bash
dotnet run --project src/backend/Api/Api.csproj         # API on http://localhost:5180
dotnet run --project src/backend/Service/Service.csproj  # Background service
cd src/frontend && npm run dev                           # Frontend on http://localhost:5173
```

## Database

### Migrations

The API applies EF Core migrations automatically on startup. Manual migration:

```bash
dotnet ef database update \
  --project src/backend/Core/Core.csproj \
  --startup-project src/backend/Api/Api.csproj
```

### Data aggregation (TimescaleDB)

Sensor readings are stored in a TimescaleDB hypertable with automatic tiered aggregation:

| Tier | Resolution | Retention | Source |
|------|-----------|-----------|--------|
| Raw  | Every data point | 7 days | `sensor_readings` |
| 5-min | 5-minute avg/min/max | 6 months | `sensor_readings_5min` (continuous aggregate) |
| 1-hour | 1-hour avg/min/max | Forever | `sensor_readings_1h` (continuous aggregate) |

The query layer automatically selects the appropriate tier based on the requested time range. Compression is enabled on raw data older than 2 days (~90% disk savings).

The 1-hour aggregate is built hierarchically on the 5-minute aggregate for efficiency. Both aggregates have real-time aggregation enabled, so queries always include the latest data even before materialization.

## Testing

```bash
dotnet test Yrki.IoT.slnx               # All backend tests
dotnet test src/backend/tests/tests.csproj  # Unit tests only
cd src/frontend && npm test              # Frontend tests
```

## Frontend

```bash
cd src/frontend
npm install          # Install dependencies
npm run dev          # Dev server on http://localhost:5173
npm run build        # Production build
npm run openapi:types   # Regenerate TypeScript types from backend OpenAPI
```

The OpenAPI types are generated from `http://localhost:5180/swagger/v1/swagger.json` by default. Override with `OPENAPI_URL` if needed.

### Feature flags

The frontend build supports feature flags via Vite build args:

| Flag | Default | Description |
|------|---------|-------------|
| `VITE_ENABLE_BUILDINGS` | `true` | 3D BIM building views |
| `VITE_ENABLE_FORECAST` | `true` | Prophet sensor forecast |
| `VITE_ENABLE_DRIVEBY` | `true` | Drive-by gateway mapping |
| `VITE_ENABLE_MAP` | `true` | Map view |

### Routes

`/sensors`, `/sensors/:id`, `/sensors/:id/:type`, `/gateways`, `/gateways/:id`, `/locations`, `/locations/:id`, `/new-sensors`, `/raw-payloads/:id`, `/buildings`, `/buildings/:id`, `/map`, `/driveby`, `/import`, `/export`, `/users`, `/auth/callback`

## Configuration

### Environment variables

Key environment variables (see `.env.prod.example` for production template):

| Variable | Description |
|----------|-------------|
| `ConnectionStrings__DatabaseConnectionString` | PostgreSQL connection string |
| `Encryption__MasterKey` | AES key for encrypting stored device keys (base64, 32 bytes) |
| `MagicLink__FrontendBaseUrl` | Base URL for magic link emails |
| `Email__ConnectionString` | Azure Communication Services connection string |
| `Email__SenderAddress` | Email sender address for magic links |
| `Admin__Email` | Admin user seeded on startup |
| `RabbitMq__Host/Port/Username/Password` | RabbitMQ connection |
| `Mqtt__Enabled/Host/Port/Topic` | MQTT ingestion (topic default: `wmbus/raw`) |
| `Prophet__BaseUrl` | Prophet forecast service URL |

### Encryption master key

Encrypted device keys depend on `Encryption__MasterKey`. For local dev, docker-compose provides a default. Changing it after storing keys will make previously stored keys undecryptable. Generate a new key:

```bash
openssl rand -base64 32
```

## Production deployment

### First-time provisioning (Hetzner Cloud)

The `provisioning/` directory contains scripts for automated server setup:

```bash
./provisioning/provision.sh       # Interactive: create server, install Docker, deploy
```

This creates a Hetzner Cloud server, installs Docker, generates credentials, builds and deploys all images, and optionally sets up DNS via Cloudflare. See [provisioning/README.md](provisioning/README.md) for details.

Required: Hetzner API token in `.secrets/hetzner.token`.

### Deploying updates

Every push to `main` is tested and deployed by [the CI and deploy workflow](.github/workflows/ci-deploy.yml). It can also be started manually from the Actions tab. Pull requests are tested only.

The workflow reads these secrets from the `production` environment in GitHub, which only `main` can use:

| Secret | Content |
|---|---|
| `DEPLOY_HOST` | Server IP or hostname |
| `DEPLOY_SSH_KEY` | Private key used only for deployments |
| `DEPLOY_KNOWN_HOSTS` | SSH host key of the server |
| `PROD_ENV` | Full content of `.env.prod`, which replaces the file on the server on every deploy |

The images from the previous deploy are kept on the server with the tag `previous`.

To deploy manually from a local machine:

```bash
REMOTE_HOST=<server-ip> ./deploy.sh
```

This builds all images locally (API, Service, Frontend, Prophet), transfers them to the server via SSH, syncs config files, and restarts services. The API applies database migrations automatically on startup.

### Production architecture

```text
Internet -> Caddy (HTTPS/Let's Encrypt) -> Frontend (Nginx)
                                        -> API (.NET) -> PostgreSQL/TimescaleDB
                                                      -> Prophet (Python)
                                        -> SignalR hub

MQTT broker (Mosquitto) -> Service (.NET) -> RabbitMQ -> API
```

Production uses `docker-compose.prod.yml` with Caddy for automatic HTTPS. The `.env.prod` file on the server contains all secrets (see `.env.prod.example` for the template).

### Other provisioning scripts

```bash
./provisioning/list-instances.sh          # List running Yrki instances
./provisioning/deploy-simulator.sh        # Deploy simulator with demo data
./provisioning/upgrade.sh                 # Interactive upgrade of existing instance
./provisioning/teardown.sh                # Delete an instance (interactive)
```

## Data flow

```mermaid
flowchart LR
    gateway[Gateway / MQTT publisher]
    mqtt[Mosquitto MQTT]
    service[Backend Service]
    raw[(raw_payloads)]
    parser[WMBus parser]
    readings[(sensor_readings)]
    agg5[sensor_readings_5min]
    agg1h[sensor_readings_1h]
    gatewayReadings[(gateway_readings)]
    api[Backend API]
    prophet[Prophet]
    signalr[SignalR hub]
    ui[React frontend]

    gateway --> mqtt
    mqtt --> service
    service --> raw
    service --> parser
    parser --> readings
    readings -.->|continuous aggregate| agg5
    agg5 -.->|continuous aggregate| agg1h
    service --> gatewayReadings
    readings --> api
    agg5 --> api
    agg1h --> api
    gatewayReadings --> api
    raw --> api
    api --> prophet
    api --> ui
    signalr --> ui
    service --> signalr
```

## Notes

- Local dev data is persisted under `volumes/`.
- The compose setup mounts `~/.nuget/NuGet/NuGet.Config` for NuGet authentication.
- The repository uses a vertical-slice architecture. See [ARCHITECTURE.md](ARCHITECTURE.md) and [AGENTS.md](AGENTS.md).
