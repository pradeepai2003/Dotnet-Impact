# Task 3.9 — Short notes on 8 more design patterns

## Builder (creational)
Builds a complex object step by step through a fluent API, keeping construction separate from the final representation. Avoids constructors with long parameter lists ("telescoping constructors"). `Build()` can validate the whole object before returning it.
**Use case:** `WebApplication.CreateBuilder()` / `StringBuilder` / building an HTTP request with optional headers, query and body.

## Prototype (creational)
Creates new objects by cloning an existing instance instead of constructing from scratch. Useful when setup is expensive or the exact type is only known at runtime. Watch shallow vs deep copy (C# records give a shallow copy via `with`).
**Use case:** Copying a pre-configured report template and tweaking only the title and date range.

## Decorator (structural)
Wraps an object in another object implementing the same interface to add behaviour without changing or subclassing the original. Decorators can be stacked in any order at runtime.
**Use case:** `new GZipStream(new BufferedStream(fileStream))`, or wrapping a repository with a caching/logging decorator.

## Command (behavioural)
Turns a request into an object (`Execute()`, optionally `Undo()`), so requests can be queued, logged, retried or undone. Decouples the invoker (button, scheduler) from the receiver doing the work.
**Use case:** Undo/redo in a text editor; MediatR requests/CQRS commands in Web APIs.

## Template Method (behavioural)
A base class defines the skeleton of an algorithm in a non-virtual method and lets subclasses override specific steps. The order of steps stays fixed; only the details vary.
**Use case:** A `DataImporter` base with `Import()` = Open → Parse → Validate → Save, where CSV/Excel importers override `Parse()`.

## Mediator (behavioural)
Objects talk through a central mediator instead of referencing each other directly, turning many-to-many dependencies into one-to-many. Reduces coupling between components.
**Use case:** A chat room routing messages between users; MediatR dispatching requests to handlers in ASP.NET Core.

## Chain of Responsibility (behavioural)
A request passes along a chain of handlers; each one either handles it or forwards it to the next. Senders don't know which handler will finish the job, and handlers can be added or reordered.
**Use case:** ASP.NET Core middleware pipeline (auth → logging → routing); expense approval (team lead → manager → director).

## State (behavioural)
An object changes its behaviour when its internal state changes, by delegating to a state object instead of using large `switch`/`if` blocks. Each state class handles its own transitions.
**Use case:** Order lifecycle (Pending → Paid → Shipped → Delivered/Cancelled), where `Cancel()` behaves differently in each state.
