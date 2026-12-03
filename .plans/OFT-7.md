# OFT-7 — Work mode on offers: onsite, hybrid, remote

Baseline: `main` @ `ef4e094`. Requirement sources: Jira OFT-7 and `.plans/OFT-7-clarifications.md` (clarifications win where they differ).

---

## Summary

Offers get a **work mode** with three API values — `onsite`, `hybrid`, `remote` (Polish labels live only in the apps). The employer sets it when creating an offer through `POST /employer/offers`; an offer created without one gets `onsite`, the same value existing offers receive. The public `GET /offers` gains a `workMode` filter that takes one or several comma-separated values. `GET /offers/{id}`, the public list items and the employer responses return `workMode`, and `OfferPublished` carries it. A remote offer is not tied to a place of work, so the city becomes required only for `onsite` and `hybrid` offers. `contracts/provided/openapi.yaml` and `events.yaml` describe the new field.

Starting point: the existing service; the change follows the path the `category` field already takes (DTOs in `Ofertownia.Offers.Contracts`, validation in `OfferValidator`, Dapper SQL in `OffersRepository`, mapping in the handlers, ForwardOnly FluentMigrator migrations, API tests on Testcontainers with the MassTransit test harness). Unlike `category`, the work mode is a C# enum in the API surface, mapped to string codes in the data layer.

Prior learnings consulted: `.knowledge/dane-demo-i-dzien-d.md` (the seed file is a copy from `ofertownia-platform` and is not edited by hand; the seed loads only into an empty database, after the migrations) — shaped the decision to write `onsite` in `SeedLoader` rather than in the seed file.

*Key new concept: an enumerated offer attribute that is filterable with several values at once and that decides whether the city is required.*

---

## Size estimate

**Estimated lines changed:** ~210 (production code only) across 26 files — **≤ 500**.

Breakdown: migrations ~50, `WorkMode` and `WorkModeCodes` ~45, DTOs, rows and validator ~35, repository and seed loader ~30, endpoints and handlers ~20, contract YAML and README ~30.

---

## Scope

**In scope:**

- `WorkMode` enum (`onsite`, `hybrid`, `remote` in JSON) and `WorkModeCodes` mapping to the codes stored in `offers.work_mode`.
- Migrations: new `work_mode` column, existing offers set to `onsite`, `city` no longer mandatory in the table.
- Employer API: `workMode` in the `POST /employer/offers` body (default `onsite`), in `EmployerOfferItem` and `EmployerOfferDetails`, and in the publish response.
- Public API: `workMode` filter on `GET /offers` (comma-separated, several values); `workMode` in `OfferListItem` and `OfferDetails`.
- City required only for `onsite` and `hybrid`; `OfferDetails` and `InternalOfferResponse` allow an empty city.
- `OfferPublished.workMode` (C# record and `events.yaml`).
- Seed loader writes `onsite` for demo offers.
- `contracts/provided/openapi.yaml`, `contracts/provided/events.yaml`, README endpoint table.
- Unit and API tests.

**Out of scope:**

- Candidate app and employer panel (separate tickets; they keep using the same endpoints).
- `ofertownia-notifications` and other services: `OfferPublished` only gains a field, and no service consumes it today (notifications handles `ApplicationSubmitted` and `OfferExpired`).
- `workMode` in `GET /internal/offers/{id}` — no consumer needs it.
- Editing `seed/offers-seed.json` (copy from `ofertownia-platform`).
- Index on `work_mode`: the column has three values and the public list always filters it together with `status` on a small table (40 demo offers), so the planner would not use one.

---

## Codebase changes

Starting point: existing service at `main` (`ef4e094`); entries diff against it.

→ **[`.plans/OFT-7-changes.md`](./OFT-7-changes.md)**

---

## Architecture

```
POST /employer/offers { ..., workMode? }
        │  JSON → WorkMode enum (converter on the type, N1)
        ▼
OfferValidator ── workMode ?? onsite; city required for onsite / hybrid
        ▼
OffersRepository.InsertDraftAsync ── work_mode = WorkModeCodes.ToCode(...)
        ▼
POST /employer/offers/{id}/publish ── OfferPublished { ..., workMode } ─► RabbitMQ

GET /offers?city=&category=&workMode=hybrid,remote
        │  "hybrid,remote" → [Hybrid, Remote] (Enum.Parse, ignore case)
        ▼
where status = 'published'
  and lower(city) = lower(@city)        -- only if city given
  and work_mode = any(@workModes)       -- only if workMode given
```

**Key architectural observations:**

1. **Enum at the API, codes in the database** — `WorkMode` is a C# enum with `JsonStringEnumMemberName` names, so requests, responses and the test client all use `onsite`/`hybrid`/`remote` without extra converters in `Program.cs`. The table stores the same codes as text (like `category` and `status`); `WorkModeCodes` is the single place that maps between the two. *Alternative:* string codes end to end like `category` — rejected, an enum gives the handlers and tests a closed set of values.
2. **Every offer has a work mode** — the column is `not null`; existing rows become `onsite`, and a draft created without a work mode gets `onsite` as well. *Consequence:* publish needs no new check and the event always carries a value.
3. **City depends on the work mode** — `city` stays a column of every offer, but only `onsite` and `hybrid` offers must fill it. The public detail DTO and the internal DTO therefore carry `string?` city.
4. **Filters combine with `and`** — `workMode` is one more condition next to `city`, `category` and `q`.

---

## Implementation steps

### 1. Migrations

Add three ForwardOnly migrations (N3, N4, N5), in this order: `AddOfferWorkModeMigration` [2026120301] adds `work_mode varchar(10) not null`; `BackfillOfferWorkModeMigration` [2026120302] sets `onsite` on every existing offer; `AllowEmptyCityForRemoteOffersMigration` [2026120303] drops the `not null` constraint from `city`. No existing migration is touched. In the same step make the two places that insert offers directly write the new column: `SeedLoader` writes `onsite` (M15) and the test step `OfferSteps.GivenOfferAsync` gets a `workMode` parameter with default `onsite` (M22).

### 2. API test for publishing with a work mode

Add `PublishOffer_WithWorkMode_ReturnsWorkMode` to `EmployerOffersTests` (first test of M24): create a draft through `POST /employer/offers` with `WorkMode = WorkMode.Remote`, publish it and assert that the publish response carries `WorkMode.Remote`. Run `dotnet test --filter PublishOffer_WithWorkMode_ReturnsWorkMode` — it must pass before moving on.

### 3. Offer model

Create the `WorkMode` enum in the contracts project (N1) and `WorkModeCodes` (N2). Add `WorkMode` to `OfferContent` (M8) and the work mode code to `OfferRow` and `PublicOfferRow` (M9, M10); `OfferContent.City` becomes `string?`. In `OfferValidator` (M13) the city is required only when the work mode is `onsite` or `hybrid`. `OfferDetails.City` (M2), `InternalOfferRow.City` (M11) and `InternalOfferResponse.City` (M6) become nullable, because a remote offer may have no city. Add the mapping tests (N6).

### 4. Employer API

- `OfferRequest` gets `WorkMode? WorkMode` (M1); the JSON value binds to the enum through the converter declared on the type (N1).
- `POST /employer/offers`: `OfferValidator` (M13) takes the body value and uses `WorkMode.Onsite` when the body has none, so every draft has a work mode. `InsertDraftAsync` writes `work_mode` (M14).
- Employer responses return `workMode`: `EmployerOfferDetails` and `EmployerOfferItem` (M4, M5), mapped in `ToItem`/`ToDetails` (M18).
- `POST /employer/offers/{id}/publish` returns the offer with its `workMode`. The work mode is already set on every draft, so publish keeps its existing checks (404, 409) and adds none (M18).

### 5. Public list `GET /offers`

- `OffersEndpoints` binds a `workMode` query parameter (M16). `OffersHandler.ListAsync` (M17) splits it on commas and parses each value with `Enum.Parse<WorkMode>(value, ignoreCase: true)` into `OfferSearch.WorkModes` (M12).
- `OffersRepository.ListPublishedAsync` (M14) adds `o.work_mode = any(@workModes)`. The `city` condition stays as it is (`lower(o.city) = lower(@city)`) and is combined with the work mode filter by `and`.
- `OfferDetails` and `OfferListItem` return `workMode` (M2, M3, M17).

### 6. Event and contract

`OfferPublished` gets `WorkMode` (M7), filled from the published row in `PublishAsync` (M18). `openapi.yaml` (M19) gets the `WorkMode` schema, the `workMode` query parameter and the `workMode` property in `OfferListItem`, `OfferDetails`, `OfferRequest`, `EmployerOfferItem` and `EmployerOfferDetails`; `events.yaml` (M20) gets `workMode` in `OfferPublished`. README endpoint row (M21).

### 7. Tests

- Unit: work mode ↔ code mapping and JSON names (N6); validator — default `onsite`, remote offer without a city, city required for `onsite`/`hybrid` (M27).
- API: create with and without a work mode, remote offer without a city, publish with the work mode in the response and in `OfferPublished` (M24); list with one and with two filter values, combination with `category` and `q`, `workMode` in list items and details (M25); seed gives `onsite` (M26). Test client gets the `workMode` parameter (M23).
- Run `dotnet test` (Docker required).

---

## Acceptance criteria

1. **Build** — `dotnet build` succeeds with no new warnings.
2. **Tests** — `dotnet test` passes, including the new tests listed in `-changes.md` M24–M27 and N6.
3. **Single filter value** — with offers A (`onsite`) and B (`remote`): `GET /offers?workMode=remote` → items `[B]` (`List_filters_by_work_mode`).
4. **Several filter values** — with A (`onsite`), B (`hybrid`), C (`remote`): `GET /offers?workMode=hybrid,remote` → items `{B, C}` (`List_filters_by_two_comma_separated_work_modes`).
5. **Filters combine** — `GET /offers?category=it&workMode=remote` returns only remote IT offers (`List_combines_work_mode_with_category_filter`).
6. **Responses** — `GET /offers/{id}`, `GET /offers` items, `GET /employer/offers` items and `GET /employer/offers/{id}` include `workMode` as `onsite`, `hybrid` or `remote`.
7. **Create** — `POST /employer/offers` with `"workMode": "hybrid"` → 201 with `"workMode": "hybrid"`; without `workMode` → 201 with `"workMode": "onsite"`.
8. **Remote offer without a city** — `POST /employer/offers` with `"workMode": "remote"` and no `city` → 201, `city` is `null`; the same body with `"workMode": "onsite"` → 400 with `errors.city`.
9. **Publish** — publishing a `remote` draft → 200 with `"workMode": "remote"`, and the test harness has one `OfferPublished` equal to the expected record with `WorkMode = "remote"` and all previous fields unchanged.
10. **Existing offers** — after seeding, `select count(*) from offers where work_mode = 'onsite'` = 40 (`Seed_gives_every_offer_onsite_work_mode`).
11. **Contracts** — `grep -n workMode contracts/provided/openapi.yaml` shows the parameter and the property in `OfferListItem`, `OfferDetails`, `OfferRequest`, `EmployerOfferItem`, `EmployerOfferDetails`; `events.yaml` lists `workMode` in `OfferPublished.required`. `git diff --stat contracts/consumed/` is empty.
12. **Migrations additive** — `git diff --stat src/Ofertownia.Offers.Database/Migrations/` shows only the three new files.
13. **No personal data in logs** — no new log statements; existing ones unchanged.

---

## Open questions

1. **Should `OfferListItem` (public list) carry `workMode`?** The acceptance criteria name `GET /offers/{id}` and the employer responses only.
   - **Plan A (recommended):** add it — the list is filterable by it and the candidate cards can show it; additive.
   - **Plan B:** omit it — minimal, but the candidate app would need a details call per card.
   - **Default:** Plan A.

2. **Repeated query keys (`workMode=hybrid&workMode=remote`)** — not part of the contract, which defines the comma-separated form only.
   - **Default:** leave undocumented and untested.

3. ~~**Values and labels**~~ — **resolved** via clarifications: `onsite`/`hybrid`/`remote`, labels only in the apps.
4. ~~**Work mode of existing offers**~~ — **resolved** via clarifications: `onsite`.
5. ~~**Several values in the filter**~~ — **resolved** via clarifications: comma-separated (`workMode=hybrid,remote`).

**Risks to highlight in the plan PR:**

- `OfferPublished` gains a required `workMode` — additive; no service consumes the event today.
- Public responses change shape (`workMode` added) — additive; the apps ignore unknown fields.
