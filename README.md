# TravelEngine API

REST API for documenting trips.

## Requirements

- .NET 10 SDK
- Docker with Docker Compose

## Local setup

### 1. Configuration

Create a `.env` file in the repository root:

```dotenv
POSTGRES_DB=travelengine
POSTGRES_USER=travelengine
POSTGRES_PASSWORD=travelengine
ConnectionStrings__DefaultConnection="Host=127.0.0.1;Port=5435;Database=travelengine;Username=travelengine;Password=travelengine"
Jwt__SigningKey=<generated_key>
DevUser__Password=TravelEngineDev123!
```

Generate a JWT signing key and set it as the value of `Jwt__SigningKey`.

**Windows (PowerShell):**

```powershell
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$key = New-Object byte[] 32
$rng.GetBytes($key)
$rng.Dispose()
[Convert]::ToBase64String($key)
```

**Linux:**

```bash
openssl rand -base64 32
```

### 2. Database

```bash
docker compose up -d
dotnet tool restore
dotnet ef database update --project src/TravelEngine.Infrastructure --startup-project src/TravelEngine.Api
```

### 3. Run the API

```bash
dotnet run --project src/TravelEngine.Api
```

Swagger: https://localhost:7000/swagger

If you encounter HTTPS certificate issues:

```bash
dotnet dev-certs https --trust
```

## Test accounts

| Email | Password | Role |
|---|---|---|
| user@example.com | TravelEngineDev123! | User |
| admin@example.com | TravelEngineDev123! | Admin |

Accounts are created automatically when the API starts in the Development environment.

These credentials are for local development only.
