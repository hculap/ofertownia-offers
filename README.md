# ofertownia-offers

Usługa ogłoszeń Ofertowni. Przechowuje pracodawców, osoby pracodawców, ogłoszenia o pracę
i wyświetlenia ogłoszeń.

- Pracodawca tworzy szkic, publikuje go na 30 dni (`expiresAt = publishedAt + 30 dni`), może go
  edytować i archiwizować.
- Kandydaci widzą listę opublikowanych ogłoszeń. Wygasłe ogłoszenie nadal otwiera się
  z bezpośredniego linku, ale nie przyjmuje aplikacji.
- Zadanie w tle (`OfferExpirationJob`, co `Expiration:IntervalSeconds`, domyślnie 60 s) oznacza
  opublikowane ogłoszenia po terminie jako wygasłe i dla każdego wysyła zdarzenie `OfferExpired`.
- Po publikacji usługa wysyła zdarzenie `OfferPublished`.

Stos: .NET 10, ASP.NET Core (minimal API), PostgreSQL (Dapper, FluentMigrator),
RabbitMQ (MassTransit 8).

## Endpointy

| Metoda | Ścieżka | Opis |
|---|---|---|
| GET | `/health` | Stan usługi: 200, gdy baza odpowiada, 503 w przeciwnym razie |
| GET | `/offers?q=&city=&category=` | Opublikowane ogłoszenia, od najnowszej publikacji |
| GET | `/offers/{id}` | Ogłoszenie opublikowane albo wygasłe |
| POST | `/offers/{id}/views` | Zapis wyświetlenia, `source`: `list`, `search` albo `direct` |
| GET | `/employer/profile` | Pracodawca i osoba z nagłówków demo |
| GET | `/employer/offers?status=` | Ogłoszenia pracodawcy |
| POST | `/employer/offers` | Nowe ogłoszenie (szkic) |
| GET | `/employer/offers/{id}` | Ogłoszenie pracodawcy z opisem |
| PUT | `/employer/offers/{id}` | Edycja szkicu albo opublikowanego ogłoszenia |
| POST | `/employer/offers/{id}/publish` | Publikacja szkicu na 30 dni |
| POST | `/employer/offers/{id}/archive` | Archiwizacja ogłoszenia opublikowanego albo wygasłego |
| GET | `/employer/offers/{id}/views/daily?from=&to=` | Wyświetlenia ogłoszenia dzień po dniu, także dni bez wyświetleń |
| GET | `/internal/offers/{id}` | Ogłoszenie w dowolnym statusie, dla innych usług |
| GET | `/internal/employers` | Pracodawcy i ich osoby, dla przełącznika użytkownika demo |

Endpointy `/employer/...` wymagają nagłówków `X-Demo-Employer-Id` i `X-Demo-User-Id`
(bez prawdziwego logowania, nagłówki ustawia warstwa serwerowa aplikacji webowej). Ogłoszenie innego
pracodawcy zwraca 404. Błędy mają format `application/problem+json` z polskim tytułem.
Szczegóły: `contracts/provided/openapi.yaml`.

## Struktura

| Katalog | Zawartość |
|---|---|
| `src/Ofertownia.Offers.Api` | host, `Program.cs`, `Endpoints/` (mapowanie tras), `Handlers/` (logika endpointów) |
| `src/Ofertownia.Offers` | reguły i walidacja ogłoszeń, repozytoria (Dapper), zadanie wygaszania, ładowanie danych demo |
| `src/Ofertownia.Offers.Database` | migracje FluentMigrator (`Migrations/`) |
| `src/Ofertownia.Offers.Contracts` | DTO żądań i odpowiedzi, zdarzenia (`Events/`, przestrzeń nazw `Ofertownia.Events`) |
| `tests/Ofertownia.Offers.UnitTests` | testy czystej logiki (NUnit) |
| `tests/Ofertownia.Offers.ApiTests` | testy API: `WebApplicationFactory` + Postgres w Testcontainers |
| `seed/offers-seed.json` | dane demo (kopia z `ofertownia-platform`, nie edytujemy ręcznie) |

## Testy

```bash
dotnet test
```

Testy API uruchamiają Postgresa w kontenerze (Testcontainers), więc Docker musi działać. Cały stos
(`compose`) nie jest potrzebny: RabbitMQ zastępuje harness testowy MassTransit, a czas
`FakeTimeProvider`. Szybki test dymny jednego endpointu:

```bash
dotnet test --filter Category=Smoke
```

Obraz Postgresa w testach można zmienić zmienną `OFERTOWNIA_TEST_POSTGRES_IMAGE`
(domyślnie `postgres:17-alpine`).

## Uruchomienie lokalne

Potrzebny jest Postgres z bazą `offers` (np. ze stosu z `ofertownia-platform`).

```bash
cp .env.example .env   # uzupełnij hasło
set -a; source .env; set +a
dotnet run --project src/Ofertownia.Offers.Api
```

Wartość `ConnectionStrings__Database` w `.env` musi być w apostrofach, bo zawiera `;`, a bez nich
`source` potnie ją na osobne polecenia.

Usługa słucha na `http://localhost:5101`. Migracje uruchamiają się przy starcie. Dane demo ładują się
tylko do pustej bazy i tylko po włączeniu:

```bash
Seed__Enabled=true Seed__DataDay=$(date -u +%F) dotnet run --project src/Ofertownia.Offers.Api
```

Zdarzenia wymagają RabbitMQ (`RabbitMq__Host`, `RabbitMq__Username`, `RabbitMq__Password`).
Bez brokera usługa startuje, a `/health` zwraca 200, ale publikacja ogłoszenia czeka, aż MassTransit
połączy się z brokerem.

## Konfiguracja

| Klucz (zmienna środowiskowa) | Znaczenie | Domyślnie |
|---|---|---|
| `ConnectionStrings__Database` | połączenie z Postgresem (Npgsql) | brak, wymagane |
| `RabbitMq__Host`, `RabbitMq__Username`, `RabbitMq__Password` | broker | `localhost`, `guest`, `guest` |
| `Seed__Enabled` | ładowanie danych demo do pustej bazy przy starcie | `false` |
| `Seed__DataDay` | dzień D (`yyyy-MM-dd`), względem którego liczone są daty w danych demo | brak, wymagane przy `Seed__Enabled=true` |
| `Seed__Path` | katalog z `offers-seed.json` względem katalogu aplikacji | `seed` |
| `Expiration__IntervalSeconds` | co ile sekund działa zadanie wygaszania | `60` |
| `ASPNETCORE_HTTP_PORTS` | port HTTP w kontenerze | `8080` |

## Obraz Dockera

```bash
docker build -t ofertownia-offers:local .
```

Obraz działa na `mcr.microsoft.com/dotnet/aspnet:10.0-alpine` jako użytkownik `app`, słucha na
porcie 8080 i zawiera katalog `seed/`. Workflow `.github/workflows/images.yml` buduje obraz dla
`linux/amd64` i `linux/arm64` i publikuje go w `ghcr.io/hculap/ofertownia-offers`.

## Kontrakty

- `contracts/provided/openapi.yaml`: HTTP API tej usługi (OpenAPI 3.1).
- `contracts/provided/events.yaml`: zdarzenia `OfferPublished` i `OfferExpired` (JSON Schema)
  z opisem nazw w RabbitMQ i MassTransit.
- `contracts/consumed/`: kopie kontraktów innych usług. Usługa ogłoszeń nie woła innych usług,
  więc katalog jest pusty.

Mapa usług, zdarzeń i portów: repozytorium `ofertownia-platform`.
