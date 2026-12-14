# Order Processing: Dependency Injection in ASP.NET Core

Intermediate level task for Dependency Injection (DI) patterns, service lifetimes, factory pattern, and Minimal API method injection.

**Estimated time:** ~3 hours

Requires [.NET 10.0 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) or later.

## Prerequisites

- Basic C# and ASP.NET Core Minimal API

First task in the **Order Processing** series — later assignments build on this solution.

## Scope

| Area | Location | Status |
|------|----------|--------|
| Repository, demo services, middleware, models, interfaces | `InMemoryOrderRepository`, `SimplePricingService`, `LifetimeDemoService`, `DependencyInjectionDemoMiddleware`, `Models/`, `Services/Interfaces/` | **Provided — do not rewrite** |
| Validation & pricing | `OrderValidator.cs`, `PricingService.cs` | Stub (`NotImplementedException`) |
| Order orchestration | `OrderService.cs` | Stub — constructor + `ProcessOrderAsync` |
| Factory | `PricingServiceFactory.cs` | Stub |
| Composition root | `Program.cs` | Host scaffold + **TODO** comments |

`Program.cs` already calls `WebApplication.CreateBuilder` and `app.Run()`. Register services **before** `builder.Build()`; middleware and routes **after** `var app = builder.Build()`.

### Project Structure

```
dependency-injection/
|-- OrderProcessing/
|   |-- Models/
|   |-- Services/
|   |-- Middleware/
|   |-- api.http
|   |-- Program.cs
|-- OrderProcessing.Tests/
|-- OrderProcessing.slnx
```

The test project references `OrderProcessing.csproj`; types live under the `OrderProcessing` namespace.

## AutoCode contract

| Rule | Value |
|------|--------|
| Constructor injection | Services use private `readonly` fields |
| Minimal API | Method injection in route handlers |
| Invalid `POST /orders` | **500** until Error Handling assignment (not 400) |
| Middleware order | `app.UseDependencyInjectionDemo()` **before** mapped endpoints |

### Service lifetimes (`Program.cs`)

| Lifetime | Registrations |
|----------|---------------|
| **Singleton** | `IOrderRepository` → `InMemoryOrderRepository`; `ILifetimeDemoService` → factory `sp => new LifetimeDemoService()` |
| **Scoped** | `IOrderService` → `OrderService`; `IOrderValidator` → `OrderValidator`; `ILifetimeDemoService` → factory |
| **Transient** | `IPricingService` → `PricingService`; `ILifetimeDemoService` → factory |
| **Singleton (factory)** | `IPricingServiceFactory` → `PricingServiceFactory` |

`ILifetimeDemoService` is registered three times (different lifetimes) — each uses a factory delegate.

### Endpoints

| Route | `.WithName` | `.WithTags` | Handler / parameters |
|-------|-------------|-------------|----------------------|
| `POST /orders?productId&quantity&unitPrice` | `CreateOrder` | `Orders` | `async (string productId, int quantity, decimal unitPrice, IOrderService orderService)` → `ProcessOrderAsync` → `Results.Ok` |
| `GET /orders` | `GetAllOrders` | `Orders` | `(IOrderRepository repository)` → `GetAll()` → `Results.Ok` |
| `GET /di-demo` | `DependencyInjectionDemo` | `DI Demo` | `(ILifetimeDemoService singletonService, ILifetimeDemoService scopedService, ILifetimeDemoService transientService)` → JSON (see §5) |
| `GET /factory-demo?price&quantity&serviceType` | `FactoryDemo` | `DI Demo` | `(IPricingServiceFactory factory, decimal price, int quantity, string? serviceType)` → JSON (see §5) |

Query parameters bind from the query string (see [`api.http`](OrderProcessing/api.http)).

## Provided foundation

### OrderResult

| Property | Description |
|----------|-------------|
| `Id` | Assigned in `SaveAsync` (starts at **1**; **0** before save) — used in later series assignments |
| `ProductId`, `Quantity`, `Total` | Order data |
| `CreatedAt` | UTC, set in constructor |

In `ProcessOrderAsync`, return **`await repository.SaveAsync(result)`** so the client receives the persisted `Id`.

### InMemoryOrderRepository (do not rewrite)

- `SaveAsync` — next incremental `Id`, returns saved entity
- `GetAll` — all orders from singleton in-memory store

### Architecture overview

```mermaid
flowchart TB
  subgraph api [Minimal API — method injection]
    POST_orders["POST /orders\n→ IOrderService"]
    GET_orders["GET /orders\n→ IOrderRepository"]
    GET_di["GET /di-demo\n→ ILifetimeDemoService ×3"]
    GET_factory["GET /factory-demo\n→ IPricingServiceFactory"]
  end

  subgraph implement [You implement]
    OrderService
    OrderValidator
    PricingService
    PricingServiceFactory
    ProgramCs["Program.cs"]
  end

  subgraph provided [Provided]
    InMemoryOrderRepository
    OrderResult
    DiMiddleware["DependencyInjectionDemoMiddleware"]
    SimplePricing["SimplePricingService"]
    LifetimeDemoImpl["LifetimeDemoService"]
  end

  ProgramCs --> api
  ProgramCs --> DiMiddleware
  POST_orders --> OrderService
  GET_orders --> InMemoryOrderRepository
  OrderService --> OrderValidator
  OrderService --> PricingService
  OrderService --> InMemoryOrderRepository
  OrderService -->|"creates"| OrderResult
  InMemoryOrderRepository -->|"SaveAsync"| OrderResult
  GET_factory --> PricingServiceFactory
```

## Task Requirements

### 1. OrderValidator

`Validate(string productId, int quantity, decimal unitPrice)` — no ctor dependencies:

- `(false, "ProductId cannot be empty")` when `string.IsNullOrWhiteSpace(productId)`
- `(false, "Quantity must be greater than 0")` when `quantity <= 0`
- `(false, "UnitPrice must be greater than 0")` when `unitPrice <= 0`
- `(true, null)` when valid
- Multiple errors: check **productId → quantity → unitPrice**, return first failure

### 2. PricingService

Constants: `DiscountThreshold = 5`, `DiscountPercentage = 0.1m`, `MinimumOrderValue = 0m`.

`CalculateTotal(basePrice, quantity)`: `basePrice * quantity`; apply discount when `quantity > DiscountThreshold` and `total >= MinimumOrderValue` → `total *= (1 - DiscountPercentage)`.

Example: `10` × `6` → `60` → **`54`**.

### 3. PricingServiceFactory

Ctor: `IServiceProvider` (private field). `CreatePricingService(serviceType?)`:

- `null` → `"standard"`
- `"standard"` → `GetRequiredService<IPricingService>()`
- `"simple"` → `new SimplePricingService()`
- unknown → `ArgumentException` with `"Unknown pricing service type: {serviceType}"`

### 4. OrderService

Constructor injection: `IPricingService`, `IOrderRepository`, `IOrderValidator` (private readonly fields).

`ProcessOrderAsync`: validate → `ArgumentException` on failure → calculate total → create `OrderResult` → **`return await repository.SaveAsync(result)`**.

### 5. Program.cs

Implement service registration (lifetimes table above), `app.UseDependencyInjectionDemo()` before routes, and four endpoints (signatures in Endpoints table).

**`/di-demo`:** register `ILifetimeDemoService` for all three lifetimes (table above). Handler: `(ILifetimeDemoService singletonService, ILifetimeDemoService scopedService, ILifetimeDemoService transientService)`.

**Expected behavior (tests):** on one response, `singleton`, `scoped`, and `transient` `instanceId` in JSON must all differ; on two requests, `scoped.instanceId` must change (checklist).

JSON shape:

- `message`: `"Dependency Injection Lifetime Demonstration"`
- `singleton` / `scoped` / `transient`: each `{ instanceId, createdAt }` from the corresponding service
- `explanation`: `{ singleton: "One instance for the entire application lifetime", scoped: "One instance per HTTP request", transient: "New instance every time it's requested" }`

**`/factory-demo` JSON:**

- `message`: `"Factory Pattern Demonstration"`
- `serviceType`: `serviceType ?? "standard"`
- `price`, `quantity`, `total`
- `explanation`: `"Standard service applies discount for quantities > 5"` when `serviceType` is `"standard"`, else `"Simple service calculates total without discount"`

### 6. Middleware (provided)

`DependencyInjectionDemoMiddleware` adds headers `X-DI-Singleton-Instance`, `X-DI-Scoped-Instance`, `X-DI-Transient-Instance`. Register with `app.UseDependencyInjectionDemo()`.

**Scoped lifetime check:** call `/di-demo` twice and compare **`scoped.instanceId` in the JSON body** — it should change between requests. Middleware scoped header often does not change (middleware is constructed once per app).

## Code

- Follow [.editorconfig](.editorconfig) — do not change analyzer settings.
- *OrderProcessing* enables [.NET analyzers](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/overview) and [StyleCop.Analyzers](https://www.nuget.org/packages/StyleCop.Analyzers).
- Optional: [SonarLint for Visual Studio](https://marketplace.visualstudio.com/items?itemName=SonarSource.SonarLintforVisualStudio2022) before AutoCode Quality phase.

## Completion checklist

1. No `NotImplementedException` in `OrderValidator`, `PricingService`, `PricingServiceFactory`, `ProcessOrderAsync`.
2. `OrderService` ctor stores dependencies; `ProcessOrderAsync` returns **`await repository.SaveAsync(result)`**.
3. All service lifetimes registered per table above.
4. `UseDependencyInjectionDemo()` before Minimal API routes.
5. Four endpoints with exact `.WithName` / `.WithTags` from AutoCode contract.
6. `/di-demo` twice via `api.http` — **`scoped.instanceId` changes** in JSON.

## Validation

1. `dotnet build` — no errors.
2. `dotnet test` — stub **10/50**; when complete, **50/50**.
3. `dotnet run --project OrderProcessing` (`http://localhost:5000`, see [`launchSettings.json`](OrderProcessing/Properties/launchSettings.json)).

**HTTP requests file (`api.http`):** **Required local verification** — AutoCode uses `dotnet build`, `dotnet test`, and analyzers only. This is the **first task in the series** with an HTTP Client file; later tasks reuse the same pattern and refer here for REST Client setup.

Open [`OrderProcessing/api.http`](OrderProcessing/api.http) in **Rider** (built-in), **VS Code** / **Visual Studio** ([REST Client](https://marketplace.visualstudio.com/items?itemName=humao.rest-client)). Lists `/orders`, `/di-demo`, `/factory-demo`, and error cases. Comments under each request list **Expected** status/JSON when the solution is complete. Named requests use `# @name` (supported by both Rider HTTP Client and REST Client). On the stub, most routes return **404** until `Program.cs` is implemented. When complete, verify the **Completion checklist** (especially `/di-demo` twice).

On the stub, **`OrderServiceTests` fail until the `OrderService` constructor is implemented** — expected; implement ctor first, then `ProcessOrderAsync`.

```bash
git clone <repository-url>
cd dependency-injection
dotnet restore
dotnet build
dotnet test
dotnet run --project OrderProcessing
```

## Testing

```bash
dotnet test --verbosity normal
```

Public suite: services, lifetimes, factory, `OrderResult.Id`, integration endpoints. Grading: `dotnet build` + **50/50** + analyzers; AutoCode may run additional hidden checks.

## Notice

Training material for the ASP.NET Core course. Not intended for production use.
