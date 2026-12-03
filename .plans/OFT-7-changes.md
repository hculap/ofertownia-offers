# OFT-7 — Codebase changes

This file enumerates the **source-code changes** introduced by the plan — what files are added, removed, or modified. It does NOT track changes to the plan document itself; for that use git history.

Starting point: extends the existing `ofertownia-offers` service at `main` (`ef4e094`). The entries below diff against that base. Nothing is deleted.

---

## Files copied as-is

- `contracts/consumed/` — unchanged (AGENTS.md: copies, never edited here).
- `seed/offers-seed.json` — unchanged (copy from `ofertownia-platform`, `.knowledge/dane-demo-i-dzien-d.md`); seeded offers get `onsite` in `SeedLoader` (M15).
- Existing migrations — unchanged (additive-only rule); three new migrations are added (N3–N5).
- `Program.cs` — unchanged: the JSON names of `WorkMode` come from attributes on the enum (N1), not from a global converter.
- Logging — no new log statements; existing log lines already use identifiers only.

---

## Files modified

### Contracts (C# DTOs, `src/Ofertownia.Offers.Contracts/`)

### M1. `src/Ofertownia.Offers.Contracts/OfferRequest.cs`

**Change:** optional work mode in the body of `POST /employer/offers`.

```csharp
     public string? Category { get; init; }
+    public WorkMode? WorkMode { get; init; }
     public int? SalaryMin { get; init; }
```

### M2. `src/Ofertownia.Offers.Contracts/OfferDetails.cs`

```csharp
-    public required string City { get; init; }
+    public string? City { get; init; }
     public required string Category { get; init; }
+    public required WorkMode WorkMode { get; init; }
```

**Implementation notes:** `City` is `null` for a remote offer saved without a city. `JsonIgnoreCondition.Never` (`Program.cs`) keeps the key in the JSON.

### M3. `src/Ofertownia.Offers.Contracts/OfferListResponse.cs` (`OfferListItem`)

```csharp
     public required string Category { get; init; }
+    public required WorkMode WorkMode { get; init; }
```

### M4. `src/Ofertownia.Offers.Contracts/EmployerOfferDetails.cs`

```csharp
     public required string Category { get; init; }
+    public required WorkMode WorkMode { get; init; }
```

### M5. `src/Ofertownia.Offers.Contracts/EmployerOfferListResponse.cs` (`EmployerOfferItem`)

```csharp
     public required string Category { get; init; }
+    public required WorkMode WorkMode { get; init; }
```

### M6. `src/Ofertownia.Offers.Contracts/InternalOfferResponse.cs`

```csharp
-    public required string City { get; init; }
+    public string? City { get; init; }
```

### M7. `src/Ofertownia.Offers.Contracts/Events/OfferPublished.cs`

```csharp
     public required string Category { get; init; }
+    public required string WorkMode { get; init; }
     public DateTimeOffset PublishedAt { get; init; }
```

**Implementation notes:** a string code like `Category` (the event classes are copied by consumers and stay free of enums); the value comes from `offers.work_mode`.

### Domain (`src/Ofertownia.Offers/`)

### M8. `src/Ofertownia.Offers/OfferContent.cs`

```csharp
+using Ofertownia.Offers.Contracts;
+
 namespace Ofertownia.Offers;
 ...
     string Description,
-    string City,
+    string? City,
     string Category,
+    WorkMode WorkMode,
     int? SalaryMin,
```

### M9. `src/Ofertownia.Offers/OfferRow.cs`

```csharp
     public required string Category { get; init; }
+    public required string WorkMode { get; init; }
```

### M10. `src/Ofertownia.Offers/PublicOfferRow.cs`

```csharp
     public required string Category { get; init; }
+    public required string WorkMode { get; init; }
```

**Implementation notes (M9, M10):** the rows keep the stored code; handlers map it with `WorkModeCodes.FromCode`. `work_mode` → `WorkMode` relies on `DefaultTypeMap.MatchNamesWithUnderscores = true` (`Program.cs`).

### M11. `src/Ofertownia.Offers/InternalOfferRow.cs`

```csharp
-    public required string City { get; init; }
+    public string? City { get; init; }
```

### M12. `src/Ofertownia.Offers/OfferSearch.cs`

```csharp
+using Ofertownia.Offers.Contracts;
+
 namespace Ofertownia.Offers;

 /// <summary>Filters of the public offer list. <c>null</c> means "no filter".</summary>
-public sealed record OfferSearch(string? Keyword, string? City, string? Category);
+public sealed record OfferSearch(string? Keyword, string? City, string? Category, IReadOnlyList<WorkMode>? WorkModes);
```

### M13. `src/Ofertownia.Offers/OfferValidator.cs`

**Change:** the work mode defaults to `onsite`; the city is required only for `onsite` and `hybrid`.

```csharp
         var city = request.City?.Trim();
+        var workMode = request.WorkMode ?? WorkMode.Onsite;
 ...
-        if (string.IsNullOrEmpty(city))
+        if (string.IsNullOrEmpty(city) && workMode != WorkMode.Remote)
         {
             errors.Add("city", "Miasto jest wymagane.");
         }
-        else if (city.Length > CityMaxLength)
+        else if (city?.Length > CityMaxLength)
         {
 ...
         content = errors.IsEmpty
-            ? new OfferContent(title!, description!, city!, request.Category!, request.SalaryMin, request.SalaryMax)
+            ? new OfferContent(title!, description!, string.IsNullOrEmpty(city) ? null : city, request.Category!,
+                workMode, request.SalaryMin, request.SalaryMax)
             : null;
```

**Implementation notes:** the message for a missing city stays the same, so existing tests and the apps keep matching it. A remote offer that does send a city keeps it (company seat).

### M14. `src/Ofertownia.Offers/OffersRepository.cs`

**Change:** read and write `work_mode`; work mode filter on the public list.

```csharp
     private const string OfferColumns =
         """
-        id, employer_id, title, description, city, category, salary_min, salary_max, status,
+        id, employer_id, title, description, city, category, work_mode, salary_min, salary_max, status,
         created_at, updated_at, published_at, expires_at, archived_at
         """;

     private const string PublicOfferColumns =
         """
-        o.id, o.employer_id, e.name as employer_name, o.title, o.description, o.city, o.category,
+        o.id, o.employer_id, e.name as employer_name, o.title, o.description, o.city, o.category, o.work_mode,
         o.salary_min, o.salary_max, o.status, o.published_at, o.expires_at
         """;
 ...
         if (search.City is not null)
         {
             conditions.Add("lower(o.city) = lower(@city)");
         }
 ...
         if (search.Category is not null)
         {
             conditions.Add("o.category = @category");
         }
+
+        if (search.WorkModes is not null)
+        {
+            conditions.Add("o.work_mode = any(@workModes)");
+        }
 ...
                 city = search.City,
                 category = search.Category,
+                workModes = search.WorkModes?.Select(WorkModeCodes.ToCode).ToArray(),
```

`InsertDraftAsync`:

```csharp
-            insert into offers (employer_id, title, description, city, category, salary_min, salary_max, status,
-                                created_at, updated_at)
-            values (@employerId, @Title, @Description, @City, @Category, @SalaryMin, @SalaryMax, @draft, @now, @now)
+            insert into offers (employer_id, title, description, city, category, work_mode, salary_min, salary_max,
+                                status, created_at, updated_at)
+            values (@employerId, @Title, @Description, @City, @Category, @workMode, @SalaryMin, @SalaryMax, @draft,
+                    @now, @now)
 ...
                 employerId, content.Title, content.Description, content.City, content.Category,
-                content.SalaryMin, content.SalaryMax, draft = OfferStatus.Draft, now,
+                workMode = WorkModeCodes.ToCode(content.WorkMode), content.SalaryMin, content.SalaryMax,
+                draft = OfferStatus.Draft, now,
```

**Implementation notes:**
- `= any(@workModes)` with a `string[]` parameter: Dapper passes arrays to Npgsql as a Postgres array instead of expanding them into an `in (...)` list, because `FeatureSupport.Arrays` is true for Postgres. **Verified:** `Dapper.FeatureSupport.Arrays` in `~/.nuget/packages/dapper/2.1.100/lib/net10.0/Dapper.xml` ("True if the db supports array columns e.g. Postgresql").
- `FindWithEmployerAsync` selects `o.city` unchanged; with the nullable `InternalOfferRow.City` (M11) a remote offer without a city maps to `null`.

### Seeding

### M15. `src/Ofertownia.Offers/Seeding/SeedLoader.cs`

**Change:** seed format 1 has no work mode; every seeded offer is inserted as `onsite`, like existing offers.

```csharp
             offer.Category,
+            WorkMode = WorkModeCodes.Onsite,
             offer.SalaryMin,
 ...
-            insert into offers (id, employer_id, title, description, city, category, salary_min, salary_max, status,
-                                created_at, updated_at, published_at, expires_at, archived_at)
-            values (@Id, @EmployerId, @Title, @Description, @City, @Category, @SalaryMin, @SalaryMax, @Status,
+            insert into offers (id, employer_id, title, description, city, category, work_mode, salary_min, salary_max,
+                                status, created_at, updated_at, published_at, expires_at, archived_at)
+            values (@Id, @EmployerId, @Title, @Description, @City, @Category, @WorkMode, @SalaryMin, @SalaryMax, @Status,
                     @CreatedAt, @UpdatedAt, @PublishedAt, @ExpiresAt, @ArchivedAt)
```

**Implementation notes:** the seed runs after the migrations on an empty database, so the backfill (N4) never sees demo offers; `offers-seed.json` itself is not edited.

### API (`src/Ofertownia.Offers.Api/`)

### M16. `src/Ofertownia.Offers.Api/Endpoints/OffersEndpoints.cs`

```csharp
         offers.MapGet("/",
-            (string? q, string? city, string? category, OffersHandler handler, CancellationToken ct) =>
-                handler.ListAsync(q, city, category, ct));
+            (string? q, string? city, string? category, string? workMode, OffersHandler handler, CancellationToken ct) =>
+                handler.ListAsync(q, city, category, workMode, ct));
```

### M17. `src/Ofertownia.Offers.Api/Handlers/OffersHandler.cs`

```csharp
-    public async Task<IResult> ListAsync(string? q, string? city, string? category, CancellationToken cancellationToken)
+    public async Task<IResult> ListAsync(
+        string? q, string? city, string? category, string? workMode, CancellationToken cancellationToken)
     {
-        var search = new OfferSearch(EmptyToNull(q), EmptyToNull(city), EmptyToNull(category));
+        var search = new OfferSearch(EmptyToNull(q), EmptyToNull(city), EmptyToNull(category), ParseWorkModes(workMode));
 ...
             Category = row.Category,
+            WorkMode = WorkModeCodes.FromCode(row.WorkMode),
 (in GetAsync and in ToListItem)
 ...
+    private static IReadOnlyList<WorkMode>? ParseWorkModes(string? value) =>
+        string.IsNullOrWhiteSpace(value)
+            ? null
+            : value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
+                .Select(code => Enum.Parse<WorkMode>(code, ignoreCase: true))
+                .ToList();
```

**Implementation notes:** an empty `workMode` means "no filter", like the other filters (`EmptyToNull`).

### M18. `src/Ofertownia.Offers.Api/Handlers/EmployerOffersHandler.cs`

```csharp
             Category = published.Category,
+            WorkMode = published.WorkMode,
             PublishedAt = published.PublishedAt!.Value,
 ...
     private static EmployerOfferItem ToItem(OfferRow row) => new()
 ...
         Category = row.Category,
+        WorkMode = WorkModeCodes.FromCode(row.WorkMode),
 ...
     private static EmployerOfferDetails ToDetails(OfferRow row) => new()
 ...
         Category = row.Category,
+        WorkMode = WorkModeCodes.FromCode(row.WorkMode),
```

**Implementation notes:** `PublishAsync` keeps its order 404 → 409 → publish; every draft already has a work mode, so the publish response and `OfferPublished` carry it as stored.

### Contracts (YAML, `contracts/provided/`)

### M19. `contracts/provided/openapi.yaml`

```yaml
   /offers:
     get:
       parameters:
 ...
         - name: category
 ...
+        - name: workMode
+          in: query
+          description: Tryb pracy, jedna wartość albo kilka po przecinku (np. `hybrid,remote`).
+          style: form
+          explode: false
+          schema:
+            type: array
+            items:
+              $ref: '#/components/schemas/WorkMode'
+          example: hybrid,remote
 ...
+    WorkMode:
+      type: string
+      description: Tryb pracy. Etykiety (stacjonarna, hybrydowa, zdalna) są tylko w aplikacjach.
+      enum: [onsite, hybrid, remote]
+
     OfferListItem:
       type: object
-      required: [id, title, employerId, employerName, city, category, salaryMin, salaryMax, publishedAt, expiresAt]
+      required: [id, title, employerId, employerName, city, category, workMode, salaryMin, salaryMax, publishedAt,
+        expiresAt]
 ...
+        workMode:
+          $ref: '#/components/schemas/WorkMode'
 ...
     OfferDetails:
       type: object
-      required: [id, title, employerId, employerName, city, category, salaryMin, salaryMax, publishedAt, expiresAt,
-        description, status]
+      required: [id, title, employerId, employerName, city, category, workMode, salaryMin, salaryMax, publishedAt,
+        expiresAt, description, status]
 ...
+        workMode:
+          $ref: '#/components/schemas/WorkMode'
 ...
     OfferRequest:
 ...
+        workMode:
+          $ref: '#/components/schemas/WorkMode'
+          description: Tryb pracy. Gdy go brak, ogłoszenie dostaje `onsite`.
 ...
       example:
         title: Programista .NET
 ...
         category: it
+        workMode: hybrid
 ...
     EmployerOfferItem:
       type: object
-      required: [id, title, city, category, salaryMin, salaryMax, status, createdAt, publishedAt, expiresAt, archivedAt]
+      required: [id, title, city, category, workMode, salaryMin, salaryMax, status, createdAt, publishedAt, expiresAt,
+        archivedAt]
 ...
+        workMode:
+          $ref: '#/components/schemas/WorkMode'
 ...
     EmployerOfferDetails:
       type: object
-      required: [id, title, city, category, salaryMin, salaryMax, status, createdAt, publishedAt, expiresAt, archivedAt,
+      required: [id, title, city, category, workMode, salaryMin, salaryMax, status, createdAt, publishedAt, expiresAt,
+        archivedAt,
 ...
+        workMode:
+          $ref: '#/components/schemas/WorkMode'
```

**Implementation notes:** `$ref` with a sibling `description` is valid in OpenAPI 3.1 (the file declares `openapi: 3.1.0`).

### M20. `contracts/provided/events.yaml`

```yaml
-    required: [offerId, employerId, title, city, category, publishedAt, expiresAt]
+    required: [offerId, employerId, title, city, category, workMode, publishedAt, expiresAt]
 ...
         enum: [it, sprzedaz, obsluga-klienta, logistyka, finanse, marketing, administracja]
+      workMode:
+        type: string
+        enum: [onsite, hybrid, remote]
 ...
         category: it
+        workMode: hybrid
```

### M21. `README.md`

```markdown
-| GET | `/offers?q=&city=&category=` | Opublikowane ogłoszenia, od najnowszej publikacji |
+| GET | `/offers?q=&city=&category=&workMode=` | Opublikowane ogłoszenia, od najnowszej publikacji |
```

### Tests

### M22. `tests/Ofertownia.Offers.ApiTests/Steps/OfferSteps.cs`

**Change:** offers inserted by tests get a work mode (the column is `not null`); default `onsite` keeps the existing tests unchanged.

```csharp
         string category = "it",
+        string workMode = "onsite",
         int? salaryMin = 9000,
 ...
-            insert into offers (employer_id, title, description, city, category, salary_min, salary_max, status,
-                                created_at, updated_at, published_at, expires_at, archived_at)
-            values (@employerId, @title, @description, @city, @category, @salaryMin, @salaryMax, @status,
-                    @createdAt, @createdAt, @publishedAt, @expiresAt, @archivedAt)
+            insert into offers (employer_id, title, description, city, category, work_mode, salary_min, salary_max,
+                                status, created_at, updated_at, published_at, expires_at, archived_at)
+            values (@employerId, @title, @description, @city, @category, @workMode, @salaryMin, @salaryMax,
+                    @status, @createdAt, @createdAt, @publishedAt, @expiresAt, @archivedAt)
 ...
-                employerId, title, description, city, category, salaryMin, salaryMax, status,
+                employerId, title, description, city, category, workMode, salaryMin, salaryMax, status,
```

### M23. `tests/Ofertownia.Offers.ApiTests/Clients/OffersApiClient.cs`

```csharp
-    public Task<HttpResponseMessage> ListOffersAsync(string? q = null, string? city = null, string? category = null) =>
-        SendAsync(HttpMethod.Get, QueryHelpers.AddQueryString("/offers", Query(("q", q), ("city", city), ("category", category))));
+    public Task<HttpResponseMessage> ListOffersAsync(
+        string? q = null, string? city = null, string? category = null, string? workMode = null) =>
+        SendAsync(HttpMethod.Get, QueryHelpers.AddQueryString("/offers",
+            Query(("q", q), ("city", city), ("category", category), ("workMode", workMode))));
```

### M24. `tests/Ofertownia.Offers.ApiTests/EmployerOffersTests.cs`

**Change:** the first test is added in implementation step 2; the rest in step 7. Existing record-equality tests include the work mode.

```csharp
+    [Test]
+    public async Task PublishOffer_WithWorkMode_ReturnsWorkMode()
+    {
+        var created = await (await Api.CreateOfferAsync(ValidRequest() with { WorkMode = WorkMode.Remote }))
+            .ReadJsonAsync<EmployerOfferDetails>();
+
+        var response = await Api.PublishOfferAsync(created.Id);
+
+        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
+        var offer = await response.ReadJsonAsync<EmployerOfferDetails>();
+        Assert.That(offer.Status, Is.EqualTo("published"));
+        Assert.That(offer.WorkMode, Is.EqualTo(WorkMode.Remote));
+    }
+
     [Test]
     public async Task Create_returns_201_with_draft_offer()
 ...
             Category = "sprzedaz",
+            WorkMode = WorkMode.Hybrid,
             SalaryMin = 7000,
 ...
+    [Test]
+    public async Task Create_without_work_mode_creates_onsite_draft()
+    {
+        var response = await Api.CreateOfferAsync(ValidRequest() with { WorkMode = null });
+
+        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
+        var offer = await response.ReadJsonAsync<EmployerOfferDetails>();
+        Assert.That(offer.WorkMode, Is.EqualTo(WorkMode.Onsite));
+        Assert.That(offer.Status, Is.EqualTo("draft"));
+    }
+
+    [TestCase(WorkMode.Onsite, "onsite")]
+    [TestCase(WorkMode.Hybrid, "hybrid")]
+    [TestCase(WorkMode.Remote, "remote")]
+    public async Task Create_returns_work_mode_as_lowercase_code(WorkMode workMode, string code)
+    {
+        var response = await Api.CreateOfferAsync(ValidRequest() with { WorkMode = workMode });
+
+        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
+        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
+        Assert.That(json.RootElement.GetProperty("workMode").GetString(), Is.EqualTo(code));
+    }
+
+    [Test]
+    public async Task Create_saves_remote_offer_without_city()
+    {
+        var response = await Api.CreateOfferAsync(ValidRequest() with { WorkMode = WorkMode.Remote, City = null });
+
+        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
+        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
+        Assert.That(json.RootElement.GetProperty("city").ValueKind, Is.EqualTo(JsonValueKind.Null));
+        Assert.That(json.RootElement.GetProperty("workMode").GetString(), Is.EqualTo("remote"));
+    }
+
+    [TestCase(WorkMode.Onsite)]
+    [TestCase(WorkMode.Hybrid)]
+    public async Task Create_returns_400_without_city_for_onsite_and_hybrid_offers(WorkMode workMode)
+    {
+        var response = await Api.CreateOfferAsync(ValidRequest() with { WorkMode = workMode, City = " " });
+
+        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
+        var problem = await response.ReadProblemAsync();
+        Assert.That(problem.Title, Is.EqualTo("Nieprawidłowe dane"));
+        Assert.That(problem.Errors!["city"], Is.EqualTo(new[] { "Miasto jest wymagane." }));
+    }
+
+    [Test]
+    public async Task Get_returns_work_mode_of_offer()
+    {
+        var id = await Offers.GivenOfferAsync(status: OfferStatus.Draft, workMode: "hybrid");
+
+        var response = await Api.GetEmployerOfferAsync(id);
+
+        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
+        var offer = await response.ReadJsonAsync<EmployerOfferDetails>();
+        Assert.That(offer.WorkMode, Is.EqualTo(WorkMode.Hybrid));
+    }
+
+    [Test]
+    public async Task List_returns_work_mode_of_each_offer()
+    {
+        var onsite = await Offers.GivenOfferAsync(workMode: "onsite", publishedAt: Time.GetUtcNow().AddDays(-3));
+        var hybrid = await Offers.GivenOfferAsync(workMode: "hybrid", publishedAt: Time.GetUtcNow().AddDays(-2));
+        var remote = await Offers.GivenOfferAsync(workMode: "remote", publishedAt: Time.GetUtcNow().AddDays(-1));
+
+        var list = await (await Api.ListEmployerOffersAsync()).ReadJsonAsync<EmployerOfferListResponse>();
+
+        Assert.That(list.Items.Select(item => (item.Id, item.WorkMode)), Is.EqualTo(new[]
+        {
+            (remote, WorkMode.Remote),
+            (hybrid, WorkMode.Hybrid),
+            (onsite, WorkMode.Onsite),
+        }));
+    }
+
+    [Test]
+    public async Task Publish_announces_work_mode_of_draft_in_OfferPublished_event()
+    {
+        var id = await Offers.GivenOfferAsync(status: OfferStatus.Draft, title: "Analityk danych", city: "Gdańsk",
+            category: "it", workMode: "hybrid");
+        var now = Time.GetUtcNow();
+
+        await Api.PublishOfferAsync(id);
+
+        var message = Harness.Published.Select<OfferPublished>().Single().Context.Message;
+        Assert.That(message, Is.EqualTo(new OfferPublished
+        {
+            OfferId = id,
+            EmployerId = 1,
+            Title = "Analityk danych",
+            City = "Gdańsk",
+            Category = "it",
+            WorkMode = "hybrid",
+            PublishedAt = now,
+            ExpiresAt = now.AddDays(30),
+        }));
+    }
+
+    [Test]
+    public async Task Published_remote_offer_appears_in_public_list_with_work_mode()
+    {
+        var created = await (await Api.CreateOfferAsync(ValidRequest() with { WorkMode = WorkMode.Remote }))
+            .ReadJsonAsync<EmployerOfferDetails>();
+
+        await Api.PublishOfferAsync(created.Id);
+
+        var list = await (await Api.ListOffersAsync(workMode: "remote")).ReadJsonAsync<OfferListResponse>();
+        Assert.That(list.Items.Select(item => (item.Id, item.WorkMode)),
+            Is.EqualTo(new[] { (created.Id, WorkMode.Remote) }));
+    }
+
 ...
     public async Task Publish_announces_offer_with_OfferPublished_event()
     {
         var id = await Offers.GivenOfferAsync(status: OfferStatus.Draft, title: "Kierownik sklepu", city: "Łódź",
-            category: "sprzedaz");
+            category: "sprzedaz", workMode: "remote");
 ...
             Category = "sprzedaz",
+            WorkMode = "remote",
             PublishedAt = now,
 ...
     private static OfferRequest ValidRequest() => new()
 ...
         Category = "sprzedaz",
+        WorkMode = WorkMode.Hybrid,
         SalaryMin = 7000,
```

**Implementation notes:** add `using System.Text.Json;` for the raw-JSON assertions.

### M25. `tests/Ofertownia.Offers.ApiTests/PublicOffersTests.cs`

```csharp
     public async Task List_item_contains_employer_name_salary_and_dates()
     {
         var publishedAt = Time.GetUtcNow().AddDays(-2);
         var id = await Offers.GivenOfferAsync(title: "Tester oprogramowania", city: "Gdańsk", category: "it",
-            salaryMin: 9500, salaryMax: 12300, publishedAt: publishedAt);
+            workMode: "hybrid", salaryMin: 9500, salaryMax: 12300, publishedAt: publishedAt);
 ...
             Category = "it",
+            WorkMode = WorkMode.Hybrid,
             SalaryMin = 9500,
 ...
+    [Test]
+    public async Task List_filters_by_work_mode()
+    {
+        await Offers.GivenOfferAsync(workMode: "onsite");
+        var remote = await Offers.GivenOfferAsync(workMode: "remote");
+
+        var response = await Api.ListOffersAsync(workMode: "remote");
+
+        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
+        var list = await response.ReadJsonAsync<OfferListResponse>();
+        Assert.That(list.Items.Select(item => item.Id), Is.EqualTo(new[] { remote }));
+    }
+
+    [Test]
+    public async Task List_filters_by_two_comma_separated_work_modes()
+    {
+        await Offers.GivenOfferAsync(workMode: "onsite");
+        var hybrid = await Offers.GivenOfferAsync(workMode: "hybrid");
+        var remote = await Offers.GivenOfferAsync(workMode: "remote");
+
+        var response = await Api.ListOffersAsync(workMode: "hybrid,remote");
+
+        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
+        var list = await response.ReadJsonAsync<OfferListResponse>();
+        Assert.That(list.Items.Select(item => item.Id), Is.EquivalentTo(new[] { hybrid, remote }));
+    }
+
+    [Test]
+    public async Task List_accepts_spaces_after_commas_in_work_mode_filter()
+    {
+        var onsite = await Offers.GivenOfferAsync(workMode: "onsite");
+        await Offers.GivenOfferAsync(workMode: "hybrid");
+        var remote = await Offers.GivenOfferAsync(workMode: "remote");
+
+        var list = await (await Api.ListOffersAsync(workMode: "onsite, remote")).ReadJsonAsync<OfferListResponse>();
+
+        Assert.That(list.Items.Select(item => item.Id), Is.EquivalentTo(new[] { onsite, remote }));
+    }
+
+    [Test]
+    public async Task List_filter_by_work_mode_ignores_case()
+    {
+        var remote = await Offers.GivenOfferAsync(workMode: "remote");
+        await Offers.GivenOfferAsync(workMode: "onsite");
+
+        var list = await (await Api.ListOffersAsync(workMode: "REMOTE")).ReadJsonAsync<OfferListResponse>();
+
+        Assert.That(list.Items.Select(item => item.Id), Is.EqualTo(new[] { remote }));
+    }
+
+    [Test]
+    public async Task List_combines_work_mode_with_category_filter()
+    {
+        var remoteIt = await Offers.GivenOfferAsync(category: "it", workMode: "remote");
+        await Offers.GivenOfferAsync(category: "it", workMode: "onsite");
+        await Offers.GivenOfferAsync(category: "finanse", workMode: "remote");
+
+        var list = await (await Api.ListOffersAsync(category: "it", workMode: "remote")).ReadJsonAsync<OfferListResponse>();
+
+        Assert.That(list.Items.Select(item => item.Id), Is.EqualTo(new[] { remoteIt }));
+    }
+
+    [Test]
+    public async Task List_combines_work_mode_with_keyword()
+    {
+        var match = await Offers.GivenOfferAsync(title: "Programista Java", workMode: "hybrid");
+        await Offers.GivenOfferAsync(title: "Programista Java", workMode: "onsite");
+        await Offers.GivenOfferAsync(title: "Księgowa", workMode: "hybrid");
+
+        var list = await (await Api.ListOffersAsync(q: "java", workMode: "hybrid")).ReadJsonAsync<OfferListResponse>();
+
+        Assert.That(list.Items.Select(item => item.Id), Is.EqualTo(new[] { match }));
+    }
+
+    [Test]
+    public async Task List_without_work_mode_filter_returns_offers_in_every_work_mode()
+    {
+        var onsite = await Offers.GivenOfferAsync(workMode: "onsite");
+        var hybrid = await Offers.GivenOfferAsync(workMode: "hybrid");
+        var remote = await Offers.GivenOfferAsync(workMode: "remote");
+
+        var list = await (await Api.ListOffersAsync()).ReadJsonAsync<OfferListResponse>();
+
+        Assert.That(list.Items.Select(item => item.Id), Is.EquivalentTo(new[] { onsite, hybrid, remote }));
+        Assert.That(list.Items.Select(item => item.WorkMode), Is.EquivalentTo(Enum.GetValues<WorkMode>()));
+    }
+
+    [Test]
+    public async Task List_ignores_empty_work_mode_filter()
+    {
+        var id = await Offers.GivenOfferAsync(workMode: "hybrid");
+
+        var list = await (await Api.ListOffersAsync(workMode: "")).ReadJsonAsync<OfferListResponse>();
+
+        Assert.That(list.Items.Select(item => item.Id), Is.EqualTo(new[] { id }));
+    }
+
+    [Test]
+    public async Task Get_returns_work_mode()
+    {
+        var id = await Offers.GivenOfferAsync(workMode: "remote");
+
+        var response = await Api.GetOfferAsync(id);
+
+        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
+        var offer = await response.ReadJsonAsync<OfferDetails>();
+        Assert.That(offer.WorkMode, Is.EqualTo(WorkMode.Remote));
+    }
+
+    [Test]
+    public async Task Get_writes_work_mode_as_lowercase_code()
+    {
+        var id = await Offers.GivenOfferAsync(workMode: "hybrid");
+
+        var response = await Api.GetOfferAsync(id);
+
+        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
+        Assert.That(json.RootElement.GetProperty("workMode").GetString(), Is.EqualTo("hybrid"));
+    }
```

### M26. `tests/Ofertownia.Offers.ApiTests/SeedLoaderTests.cs`

```csharp
+    [Test]
+    public async Task Seed_gives_every_offer_onsite_work_mode()
+    {
+        await using var seeded = WithSeed(DataDay.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
+        var api = new OffersApiClient(seeded.CreateClient());
+
+        await using var connection = await Database.OpenConnectionAsync();
+        var onsite = await connection.ExecuteScalarAsync<long>("select count(*) from offers where work_mode = 'onsite'");
+        Assert.That(onsite, Is.EqualTo(40));
+
+        var offer = await (await api.GetOfferAsync(101)).ReadJsonAsync<OfferDetails>();
+        Assert.That(offer.WorkMode, Is.EqualTo(WorkMode.Onsite));
+    }
+
```

**Implementation notes:** `Database` is the `NpgsqlDataSource` already used by `CountAsync` in the same class.

### M27. `tests/Ofertownia.Offers.UnitTests/OfferValidatorTests.cs`

```csharp
         Category = "it",
+        WorkMode = WorkMode.Hybrid,
         SalaryMin = 9000,
 ...
         Assert.That(content, Is.EqualTo(new OfferContent(
-            "Programista .NET", "Szukamy osoby do zespołu produktowego.", "Kraków", "it", 9000, 12000)));
+            "Programista .NET", "Szukamy osoby do zespołu produktowego.", "Kraków", "it", WorkMode.Hybrid, 9000,
+            12000)));
 ...
+    [Test]
+    public void Work_mode_defaults_to_onsite()
+    {
+        var valid = OfferValidator.TryValidate(ValidRequest() with { WorkMode = null }, out var content, out _);
+
+        Assert.That(valid, Is.True);
+        Assert.That(content!.WorkMode, Is.EqualTo(WorkMode.Onsite));
+    }
+
+    [TestCase(null)]
+    [TestCase("")]
+    [TestCase("   ")]
+    public void Remote_offer_does_not_need_city(string? city)
+    {
+        var request = ValidRequest() with { WorkMode = WorkMode.Remote, City = city };
+
+        var valid = OfferValidator.TryValidate(request, out var content, out var errors);
+
+        Assert.That(valid, Is.True);
+        Assert.That(errors.IsEmpty, Is.True);
+        Assert.That(content!.City, Is.Null);
+    }
+
+    [TestCase(WorkMode.Onsite)]
+    [TestCase(WorkMode.Hybrid)]
+    public void Onsite_and_hybrid_offers_need_city(WorkMode workMode)
+    {
+        AssertSingleError(ValidRequest() with { WorkMode = workMode, City = null }, "city", "Miasto jest wymagane.");
+    }
+
+    [Test]
+    public void Remote_offer_keeps_city_when_given()
+    {
+        var request = ValidRequest() with { WorkMode = WorkMode.Remote, City = " Gdańsk " };
+
+        OfferValidator.TryValidate(request, out var content, out _);
+
+        Assert.That(content!.City, Is.EqualTo("Gdańsk"));
+    }
+
+    [Test]
+    public void City_longer_than_60_characters_is_rejected_also_for_remote_offer()
+    {
+        AssertSingleError(ValidRequest() with { WorkMode = WorkMode.Remote, City = new string('a', 61) }, "city",
+            "Nazwa miasta może mieć najwyżej 60 znaków.");
+    }
```

---

## New files (backend)

### N1. `src/Ofertownia.Offers.Contracts/WorkMode.cs` — work mode of an offer

```csharp
using System.Text.Json.Serialization;

namespace Ofertownia.Offers.Contracts;

/// <summary>Where the job is done. JSON names are the API codes: <c>onsite</c>, <c>hybrid</c>, <c>remote</c>.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<WorkMode>))]
public enum WorkMode
{
    [JsonStringEnumMemberName("onsite")]
    Onsite,

    [JsonStringEnumMemberName("hybrid")]
    Hybrid,

    [JsonStringEnumMemberName("remote")]
    Remote,
}
```

> **Verified:** `JsonStringEnumConverter<TEnum>` (since .NET 8) and `JsonStringEnumMemberNameAttribute` (since .NET 9) are in `System.Text.Json` of the shared framework; the projects target `net10.0` (`Directory.Build.props`). A converter declared on the type applies to the minimal API body binding, to `ReadFromJsonAsync` in the test client and to MassTransit alike.

### N2. `src/Ofertownia.Offers/WorkModeCodes.cs` — mapping between the enum and the stored codes

```csharp
using Ofertownia.Offers.Contracts;

namespace Ofertownia.Offers;

/// <summary>Maps <see cref="WorkMode"/> to the codes stored in <c>offers.work_mode</c> and back.</summary>
public static class WorkModeCodes
{
    public const string Onsite = "onsite";
    public const string Hybrid = "hybrid";
    public const string Remote = "remote";

    public static string ToCode(WorkMode workMode) => workMode switch
    {
        WorkMode.Onsite => Onsite,
        WorkMode.Hybrid => Hybrid,
        WorkMode.Remote => Remote,
        _ => throw new ArgumentOutOfRangeException(nameof(workMode), workMode, "Unknown work mode."),
    };

    public static WorkMode FromCode(string code) => code switch
    {
        Onsite => WorkMode.Onsite,
        Hybrid => WorkMode.Hybrid,
        Remote => WorkMode.Remote,
        _ => throw new ArgumentOutOfRangeException(nameof(code), code, "Unknown work mode code."),
    };
}
```

### N3. `src/Ofertownia.Offers.Database/Migrations/AddOfferWorkModeMigration.cs` — new column

```csharp
using FluentMigrator;

namespace Ofertownia.Offers.Database.Migrations;

/// <summary>Adds the work mode of an offer: <c>onsite</c>, <c>hybrid</c> or <c>remote</c>.</summary>
[Migration(2026120301)]
public sealed class AddOfferWorkModeMigration : ForwardOnlyMigration
{
    public override void Up()
    {
        Alter.Table("offers")
            .AddColumn("work_mode").AsString(10).NotNullable();
    }
}
```

> **Verified:** `IAlterTableAddColumnOrAlterColumnSyntax.AddColumn(string)` and `IColumnOptionSyntax.NotNullable()` in `~/.nuget/packages/fluentmigrator.abstractions/8.0.1/lib/netstandard2.0/FluentMigrator.Abstractions.xml` (pinned `FluentMigrator.Runner.Postgres` 8.0.1). `ForwardOnlyMigration` + `[Migration(yyyyMMddNN)]` mirror the existing migrations; the newest existing one is `2026111001`.

### N4. `src/Ofertownia.Offers.Database/Migrations/BackfillOfferWorkModeMigration.cs` — existing offers become on-site

```csharp
using FluentMigrator;

namespace Ofertownia.Offers.Database.Migrations;

/// <summary>Offers created before the work mode existed are on-site.</summary>
[Migration(2026120302)]
public sealed class BackfillOfferWorkModeMigration : ForwardOnlyMigration
{
    public override void Up()
    {
        Update.Table("offers")
            .Set(new { work_mode = "onsite" })
            .AllRows();
    }
}
```

> **Verified:** `IUpdateSetSyntax.Set(object)` and `IUpdateWhereSyntax.AllRows()` in the same XML docs.

### N5. `src/Ofertownia.Offers.Database/Migrations/AllowEmptyCityForRemoteOffersMigration.cs` — city optional in the table

```csharp
using FluentMigrator;

namespace Ofertownia.Offers.Database.Migrations;

/// <summary>A remote offer may be saved without a city; the application requires it for on-site and hybrid offers.</summary>
[Migration(2026120303)]
public sealed class AllowEmptyCityForRemoteOffersMigration : ForwardOnlyMigration
{
    public override void Up()
    {
        Alter.Column("city").OnTable("offers")
            .AsString(60).Nullable();
    }
}
```

> **Verified:** `IAlterExpressionRoot.Column(string)` → `IAlterColumnOnTableSyntax.OnTable(string)` → `AsString(int)` → `Nullable()` in the same XML docs; on Postgres it emits `alter table ... alter column city type varchar(60), alter column city drop not null`. The column is neither dropped nor renamed (AGENTS.md: additive migrations).

---

## New files (tests)

### N6. `tests/Ofertownia.Offers.UnitTests/WorkModeCodesTests.cs` — mapping and JSON names

```csharp
using System.Text.Json;
using Ofertownia.Offers.Contracts;

namespace Ofertownia.Offers.UnitTests;

public sealed class WorkModeCodesTests
{
    [TestCase(WorkMode.Onsite, "onsite")]
    [TestCase(WorkMode.Hybrid, "hybrid")]
    [TestCase(WorkMode.Remote, "remote")]
    public void Work_mode_maps_to_stored_code(WorkMode workMode, string code)
    {
        Assert.That(WorkModeCodes.ToCode(workMode), Is.EqualTo(code));
    }

    [TestCase("onsite", WorkMode.Onsite)]
    [TestCase("hybrid", WorkMode.Hybrid)]
    [TestCase("remote", WorkMode.Remote)]
    public void Stored_code_maps_to_work_mode(string code, WorkMode workMode)
    {
        Assert.That(WorkModeCodes.FromCode(code), Is.EqualTo(workMode));
    }

    [Test]
    public void Every_work_mode_maps_to_a_code_and_back()
    {
        foreach (var workMode in Enum.GetValues<WorkMode>())
        {
            Assert.That(WorkModeCodes.FromCode(WorkModeCodes.ToCode(workMode)), Is.EqualTo(workMode));
        }
    }

    [TestCase(WorkMode.Onsite, "\"onsite\"")]
    [TestCase(WorkMode.Hybrid, "\"hybrid\"")]
    [TestCase(WorkMode.Remote, "\"remote\"")]
    public void Json_uses_the_same_codes_as_the_database(WorkMode workMode, string json)
    {
        Assert.That(JsonSerializer.Serialize(workMode), Is.EqualTo(json));
        Assert.That(JsonSerializer.Deserialize<WorkMode>(json), Is.EqualTo(workMode));
    }

    [Test]
    public void Request_body_reads_work_mode_from_its_code()
    {
        var request = JsonSerializer.Deserialize<OfferRequest>("""{ "workMode": "remote" }""", JsonSerializerOptions.Web);

        Assert.That(request!.WorkMode, Is.EqualTo(WorkMode.Remote));
    }
}
```
