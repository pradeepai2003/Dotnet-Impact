# PATTERNS.md — Phase 3 patterns and where they show up later

Task 3.15. Each pattern built in this phase, where it lives in this repo, and the later phase that reuses it.

| Pattern | Built here | Reappears in | How it is used there |
|---|---|---|---|
| **Repository** | [Repositories.cs](Strategy&Repository&Adapter/Repository/Repositories.cs) — `IRepository<T>`, `StudentRepository`, `CourseRepository` | **Phase 7 – Data access** (ADO.NET, Dapper, EF Core) | The data layer. Every DB approach implements the same `IRepository<T>`; controllers/services don't change when storage changes. |
| **Unit of Work** | same file — `IUnitOfWork.Save()` | **Phase 7 – EF Core** | `DbContext` *is* a unit of work: `DbSet<T>` stages changes, `SaveChanges()` commits them in one transaction. |
| **Strategy** | [Payments.cs](Strategy&Repository&Adapter/Strategy/Payments.cs) — `IPaymentStrategy` + `ShoppingCart` | **Phase 5/6 – ASP.NET Core services** | Runtime choices behind an interface: payment/notification providers, pricing rules, auth schemes, selected via DI or config. |
| **Observer** | [StockTicker.cs](Singleton&Factory&Observer/Observer/StockTicker.cs) — `IStockObserver` vs C# `event` | **Phase 4–6 – Web UI & APIs** | DOM/JS events and Blazor `EventCallback` in the UI; `IOptionsMonitor.OnChange`, domain events and SignalR push notifications on the server. |
| **Factory / Factory Method** | [Vehicles.cs](Singleton&Factory&Observer/Factory/Vehicles.cs) — `VehicleFactory`, `CarFactory` | **Phase 5/6 – Dependency Injection** | Service creation: the DI container is a factory; `IHttpClientFactory`, `ILoggerFactory`, and factory delegates in `services.AddScoped(sp => ...)`. |
| **Singleton** | [Logger.cs](Singleton&Factory&Observer/Singleton/Logger.cs) — `Lazy<T>` logger | **Phase 5/6 – DI lifetimes** | `services.AddSingleton<T>()` replaces hand-written singletons (config, caches, `HttpClient` handlers). |
| **Adapter** | [XmlReportAdapter.cs](Strategy&Repository&Adapter/Adapter/XmlReportAdapter.cs) | **Phase 6/8 – Integrations** | Wrapping third-party SDKs (payment gateways, email, cloud storage) behind our own interfaces so they can be swapped and mocked. |
| **Facade** | [OrderFacade.cs](Strategy&Repository&Adapter/Facade/OrderFacade.cs) | **Phase 6 – Service layer** | Application services: one controller call (`PlaceOrder`) orchestrates repositories, payment and messaging. |
| **async/await** | [UserDataService.cs](Exceptions&Disposal&Async/Async/UserDataService.cs) | **Phase 5–7 – everywhere I/O happens** | `async` controller actions, `HttpClient`, `ToListAsync()`/`SaveChangesAsync()` in EF Core. |
| **Dispose pattern** | [TempFileManager.cs](Exceptions&Disposal&Async/Disposal/TempFileManager.cs) | **Phase 7 – Data access** | `using` for `SqlConnection`/`DbContext`; DI disposes scoped services at the end of each request. |
| **Attributes + Reflection** | [MaxLengthValidation.cs](TPL&Reflection&Attributes/Attributes/MaxLengthValidation.cs), [Invoice.cs](TPL&Reflection&Attributes/Reflection/Invoice.cs) | **Phase 5–7 – Frameworks** | `[Required]`/`[MaxLength]` model validation, `[HttpGet]`/`[Route]` routing, EF Core mapping — all discovered via reflection. |
| **IComparable / IComparer** | [Employees.cs](InterfaceVsAbstract&Static&Sorting/Sorting/Employees.cs) | **Phase 6/7 – Querying** | Default vs custom ordering for in-memory sorting; `OrderBy(..., comparer)` in LINQ queries. |

## The 8 short-note patterns

See [PATTERN-NOTES.md](Strategy&Repository&Adapter/PATTERN-NOTES.md) for full notes.

| Pattern | Reappears in |
|---|---|
| Builder | **Phase 5** – `WebApplication.CreateBuilder()`, `IHostBuilder`, EF Core `ModelBuilder` |
| Prototype | **Phase 6** – cloning DTOs/records with `with` expressions |
| Decorator | **Phase 6/7** – caching/logging decorators around repositories and services |
| Command | **Phase 6** – CQRS commands with MediatR |
| Template Method | **Phase 5/6** – `ControllerBase`, `BackgroundService.ExecuteAsync` |
| Mediator | **Phase 6** – MediatR request/handler dispatch |
| Chain of Responsibility | **Phase 5** – ASP.NET Core middleware pipeline |
| State | **Phase 6/7** – order/workflow status transitions in the domain model |
