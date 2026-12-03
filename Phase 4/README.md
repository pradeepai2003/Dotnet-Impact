# Phase 4 — Student Management Console App (MVC + Service + Repository)

A layered .NET 8 console app that manages students and teachers in memory, with a transaction log. No database, no authentication.

## Layer responsibilities

| Layer | Folder | Responsibility (and what it must never do) |
| --- | --- | --- |
| **Model** | `Models/` | Holds data only (`Student`, `Teacher`) and guards its own state (age 5–100). Never prints, never stores lists. |
| **View** | `Views/` | Renders to the console and reads raw input. Never decides if data is valid and never calls the service. |
| **Controller** | `Controllers/` | Orchestrates only: menu choice → service call → hand the result to the view. Never formats output, never touches the store. |
| **Service** | `Services/` | Owns every business rule (unique roll number, valid age, non-empty name, valid email) and records each change in the transaction log. |
| **Repository** | `Data/` | Stores entities behind `IRepository<T>`; `InMemoryRepository<T>` and `DictionaryRepository<T>` are interchangeable. |

In four lines: the **Model** is the data, the **View** is the screen, the **Controller** connects them, the **Service** decides what is allowed, and the **Repository** hides where data is kept.

## Run

```
cd "Phase 4\StudentManagementApp"
dotnet run                       # Microsoft DI container (Task 4.8)
dotnet run -- --manual           # manual DI, everything new-ed by hand (Task 4.7)
dotnet run -- --dictionary       # swap the repository implementation (either mode)
dotnet run -- --repo-test        # throwaway check of the five repository operations (Task 4.2)
```

Menu: `1` students, `2` teachers, `3` transaction log, `0` exit. Each sub-menu offers list, view by Id, add, update, delete.

## Test

```
cd "Phase 4"
dotnet test Phase4.sln
powershell -ExecutionPolicy Bypass -File ".\UnitTests\run-coverage.ps1"
```

The service layer is tested with **xUnit + Moq** (the repository is mocked). Coverage: 100% line, 97.5% branch, 103 tests.

## Design choices

- **Result object, not bool or exceptions** — `OperationResult<T>` tells the caller *that* an operation failed and *why* (every broken rule), and carries the saved entity on success. Exceptions are kept for programmer errors.
- **Lifetimes** — repositories and the transaction log are `Singleton` because they hold state; services, views and controllers are `Transient` because they are stateless. `Scoped` is not used: a console app has no request scope.
- **One-line repository swap** — `Program.BuildManually` picks the store on one line; the container uses one open-generic registration (`IRepository<>`). Tests prove both stores give identical output.
