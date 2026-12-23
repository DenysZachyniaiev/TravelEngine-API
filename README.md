# TravelEngine API

REST API do dokumentowania podróży.

## Wymagania

- .NET 10 SDK
- Docker z Docker Compose

## Uruchomienie lokalne

### 1. Konfiguracja

W katalogu głównym repozytorium utwórz plik `.env`:

```dotenv
POSTGRES_DB=travelengine
POSTGRES_USER=travelengine
POSTGRES_PASSWORD=travelengine
ConnectionStrings__DefaultConnection="Host=127.0.0.1;Port=5435;Database=travelengine;Username=travelengine;Password=travelengine"
Jwt__SigningKey=<wygenerowany_klucz>
DevUser__Password=TravelEngineDev123!
```

Wygeneruj klucz JWT i wstaw go jako wartość `Jwt__SigningKey`.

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

### 2. Baza danych

```bash
docker compose up -d
dotnet tool restore
dotnet ef database update --project src/TravelEngine.Infrastructure --startup-project src/TravelEngine.Api
```

### 3. Uruchomienie API

```bash
dotnet run --project src/TravelEngine.Api
```

Swagger: https://localhost:7000/swagger

W razie problemów z certyfikatem HTTPS:

```bash
dotnet dev-certs https --trust
```

## Konta testowe

| E-mail | Hasło | Rola |
|---|---|---|
| user@example.com | TravelEngineDev123! | User |
| admin@example.com | TravelEngineDev123! | Admin |

Konta są tworzone automatycznie przy uruchomieniu API w środowisku Development.

Podane dane służą wyłącznie do lokalnego developmentu.
