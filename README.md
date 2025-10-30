<img src="./assets/logo.png" alt="Orbitra logo" width="90">

# Orbitra
[![License: Apache-2.0](https://img.shields.io/badge/License-Apache--2.0-blue.svg)](LICENSE)

**Orbitra** is a lightweight, high-performance alternative to MediatR for modern .NET.  
It provides **compile-time (source-generated) dispatch** and a **fluent, type-safe pipeline** for cross-cutting concerns (logging, validation, metrics, auth, etc.), with predictable performance and minimal allocations.

> **Highlights**
> - **Zero-reflection dispatch** via source generation
> - Clear **Commands** vs **Queries**
> - Fluent pipeline rules: `EnabledWhen`, `Include*`, `Exclude*`, `When`, `Unless` and the fallback **`OtherwiseAll()`**
> - Runs great in Minimal APIs, ASP.NET Core, console apps, workers, etc.

---

## Packages in the Orbitra Ecosystem

Orbitra ships as three NuGet packages:

| Package | What it contains | Install |
|---|---|---|
| **Orbitra** | **Core** dispatcher **and** pipeline engine (no DI dependency). | `dotnet add package Orbitra` |
| **Orbitra.Abstractions** | Runtime contracts (requests, handlers, pipeline abstractions). | `dotnet add package Orbitra.Abstractions` |
| **Orbitra.DependencyInjection.Microsoft** | Minimal adapter for `IServiceCollection` **+** source-generated DI extensions. | `dotnet add package Orbitra.DependencyInjection.Microsoft` |

> The Microsoft adapter binds open-generic pipeline behaviours into the container and exposes **source-generated** extension methods for wiring Orbitra into `IServiceCollection`.

---


## Quick Start

```bash
dotnet add package Orbitra # adds Orbitra and Orbitra.Abstractions
dotnet add package Orbitra.Abstractions # adds Orbitra.Abstractions
dotnet add package Orbitra.DependencyInjection.Microsoft # adds Orbitra, Orbitra.Abstractions and Orbitra.DependencyInjection.Microsoft
```

---

## Generated registration

The source generator in `Orbitra.DependencyInjection.Microsoft` adds extensions like:

```csharp
using Orbitra.DependencyInjection.Microsoft.Generated;

builder.Services
    .AddDispatcher()                 // registers IDispatcher + pipeline registry
    .AddHandlers();                  // registers discovered handlers (default lifetime: Transient)
```
---

### Handler lifetime selection

You can set a **default lifetime for all discovered handlers** when calling `AddHandlers(...)`.  
Handlers that use `[HandlerLifetime(...)]` **override** that default.

```csharp
// Register all handlers as Scoped, unless a handler class has [HandlerLifetime(...)]
builder.Services
    .AddDispatcher()
    .AddHandlers(TypeLifetime.Scoped);
```

```csharp
// Per-handler override
[HandlerLifetime(TypeLifetime.Singleton)]
internal sealed class CreateUserCommandHandler : ICommandHandler<CreateUserCommand, string> { /* ... */ }
```

---

## Requests & handlers

Orbitra supports two styles:

1) **Neutral** requests using `IRequest<TResult>` and `IRequestHandler<TRequest, TResult>`  
   *Use this if you don’t want to categorize your requests.*

2) **Categorized** requests using the marker interfaces `ICommand<TResult>` / `IQuery<TResult>`  
   and their handlers `ICommandHandler<,>` / `IQueryHandler<,>`.  
   *These markers enable category-based pipeline rules like `IncludeCommands()` / `IncludeQueries()`.*

### A. Neutral (IRequest / IRequestHandler)

```csharp
using Orbitra.Abstractions.Requests;

internal sealed record PingRequest(string Message) : IRequest<string>;

internal sealed class PingRequestHandler : IRequestHandler<PingRequest, string>
{
    public Task<string> HandleAsync(PingRequest request, CancellationToken token = default)
        => Task.FromResult($"PONG: {request.Message}");
}
```

### B. Queries (IQuery / IQueryHandler)

```csharp
using Orbitra.Abstractions.Requests;

internal sealed record GetUserQuery(int Id) : IQuery<UserDto>;
internal sealed record UserDto(int Id, string Name);

internal sealed class GetUserQueryHandler : IQueryHandler<GetUserQuery, UserDto>
{
    public Task<UserDto> HandleAsync(GetUserQuery q, CancellationToken token = default)
        => Task.FromResult(new UserDto(q.Id, "Alice"));
}
```

### C. Commands (ICommand / ICommandHandler) with per-handler lifetime

```csharp
using Orbitra.Abstractions.Requests;
using Orbitra.Core;
using Orbitra.Core.Attributes;

public sealed record CreateUserCommand(string UserName) : ICommand<string>;

[HandlerLifetime(TypeLifetime.Scoped)] // overrides AddHandlers(...) default
internal sealed class CreateUserCommandHandler : ICommandHandler<CreateUserCommand, string>
{
    public Task<string> HandleAsync(CreateUserCommand command, CancellationToken token = default)
        => Task.FromResult($"User {command.UserName} created!");
}
```

---

## Dispatching

```csharp
app.MapGet("/user", (GetUserQuery query, IDispatcher dispatcher, CancellationToken token) =>
    dispatcher.DispatchAsync(query, token));        // query

app.MapPost("/user", (CreateUserCommand command, IDispatcher dispatcher, CancellationToken token) =>
    dispatcher.DispatchAsync(command, token));      // command

app.MapGet("/ping", (PingRequest request, IDispatcher dispatcher, CancellationToken token) => 
    dispatcher.DispatchAsync(request, token));      // request
```

---

## Pipelines (cross-cutting behaviours)

Create behaviours once, configure where/when they run with fluent rules.

```csharp
internal sealed class LoggingBehaviour<TRequest, TResult> : IPipelineBehaviour<TRequest, TResult>
    where TRequest : IRequest<TResult>
{
    public async Task<TResult> HandleAsync(
        TRequest request, 
        DispatchHandlerDelegate<TResult> next, 
        CancellationToken token = default)
    {
        Console.WriteLine($"Handling {typeof(TRequest).Name}");
        var result = await next();
        Console.WriteLine($"Handled {typeof(TRequest).Name}");
        return result;
    }
}
```

and then use it like this:

```csharp
builder.Services
    .AddDispatcher()
    .AddHandlers()
    .AddPipelineBehaviour(typeof(LoggingBehaviour<,>));
```

The `PipelineBehaviour` will now run for all requests that is being dispatched.

---

## Fluent rules 

Configure where/when the `PipelineBehaviour` should run with fluent rules. Chain them after the `PipelineBehaviour` you want to configure by adding for example:

```csharp
builder.Services
    .AddDispatcher()
    .AddHandlers()
    .AddPipelineBehaviour(typeof(LoggingBehaviour<,>))
        .EnabledWhen(_ => !Environment.IsProduction()); // Only enable pipeline behaviour to run in debug
```

Then you can continue to chain pipeline behaviours:

```csharp
builder.Services
    .AddDispatcher()
    .AddHandlers()
    .AddPipelineBehaviour(typeof(LoggingBehaviour<,>))
        .EnabledWhen(_ => !Environment.IsProduction())
    .AddPipelineBehaviour(typeof(QueryCachingBehaviour<,>))
        .EnabledWhen(_ => FeatureFlags.CachingEnabled)
        .IncludeQueries()
    .AddPipelineBehaviour(typeof(AuditBehaviour<,>))
        .IncludeCommands()
        .Unless(_ => Ops.IncidentMode)
        .OtherwiseAll();
```

### Rule primitives

| Rule | Meaning |
|------|---------|
| `EnabledWhen(predicate)` | Enable / disable entire chain. If this is `false`, **nothing in that chain runs** regardless of other rules. |
| `Include<TRequest>()` / `Include(typeof(...), ...)` | Run only for selected requests |
| `Exclude<TRequest>()` / `Exclude(typeof(...), ...)` | Run for all except selected requests |
| `IncludeCommands()` / `IncludeQueries()` | Category-based includes |
| `ExcludeCommands()` / `ExcludeQueries()` | Category-based excludes |
| `When(predicate)` | Conditional activation |
| `Unless(predicate)` | Conditional skip |

And extensions:
| Extension             | Use case |
|----------------------|----------|
| `WhenRequestIs<T>`   | Run **only for one specific type**. |
| `WhenRequest<T>`     | Run **only for one type** when the **predicate is true**. |
| `UnlessRequestIs<T>` | Run **for all except** this one type. |
| `UnlessRequest<T>`   | Run **for all except** when request is this type and **predicate is true**. |
| `OtherwiseAll`   | Fallback to run on everything |

Predicates receive `(Type requestType) => bool`, `(Type requestType, object request, IServiceProvider services) => bool` or a simplified `_ => bool`, and async variances of these as well.

---

### Common use cases

#### 1. Caching: cache queries, but only if caching is enabled
Queries should be cached, but only when caching is enabled

```csharp
builder.Services
    .AddDispatcher()
    .AddHandlers()
    .AddPipelineBehaviour(typeof(QueryCachingBehaviour<,>))
        .EnabledWhen(_ => FeatureFlags.CachingEnabled) // when caching is enabled
        .IncludeQueries();   // only queries
```

#### 2. Observability: metrics everywhere *except* health checks
Your health endpoint should not pollute metrics or APM charts.

```csharp
builder.Services
    .AddDispatcher()
    .AddHandlers()
    .AddPipelineBehaviour(typeof(MetricsBehaviour<,>))
        .Exclude<GetServiceHealthQuery>(); // skip health checks
```

#### 3. Incident mode: audit commands normally — audit EVERYTHING during incidents
In incident mode we want full traceability, including reads.

```csharp
builder.Services
    .AddDispatcher()
    .AddHandlers()
    .AddPipelineBehaviour(typeof(AuditBehaviour<,>))
        .IncludeCommands()
        .Unless(_ => Ops.IncidentMode) // true => ALL requests, false => commands only
        .OtherwiseAll();
```

#### 4. Exports: rate-limit only heavy report queries
Enable throttling only when parameters indicate an expensive run.

```csharp
builder.Services
    .AddDispatcher()
    .AddHandlers()
    .AddPipelineBehaviour(typeof(RateLimitBehaviour<,>))
        .WhenRequest<GenerateReportQuery>(req => req.RangeDays > 7);
```

---

### Bonus: Peak-traffic diagnostics with selective activation
**Business case:** In production when during peak traffic windows, run a detailed diagnostics pipeline **only for queries and neutral requests** (to avoid slowing down writes). Outside peak hours, run diagnostics for **all** requests to maximize insight.

This uses `EnabledWhen`, `ExcludeCommands`, `When`, and `OtherwiseAll` together:
- `EnabledWhen(IsProduction)` — feature switch is on when in production.
- `ExcludeCommands()` — scope is “not commands” (i.e., *queries* and neutral *requests*).
- `When(IsPeakWindow)` — during peaks, apply the scope (queries and neutral requests only).
- `OtherwiseAll()` — outside peaks, run for *all* requests.

```csharp
builder.Services
    .AddDispatcher()
    .AddHandlers()
    .AddPipelineBehaviour(typeof(RequestDiagnosticsBehaviour<,>))
        .EnabledWhen(_ => Environment.IsProduction())
        .ExcludeCommands()                     // scope = queries
        .When(_ => Traffic.IsPeakWindow())     // peak => queries only
        .OtherwiseAll();                       // off-peak => all requests
```

## Rule extensions

## `WhenRequestIs<T>`

Run **only for a specific request type**, without needing to cast.

**Scenario:**  
You want to run detailed logging **only** for certain queries, for example to check invoices

```csharp
.AddPipelineBehaviour(typeof(LoggingBehaviour<,>))
    .WhenRequestIs<GetInvoiceDetailsQuery>();
```

> **Equivalent to** `.Include<GetInvoiceDetailsQuery>()`  
> but with a clear *conditional gate* that can be chained with `OtherwiseAll()`.

---

## `WhenRequest<T>(predicate)`

Run **only for a specific request type**, but *also* require a predicate to be true.  
Avoids manual casting and keeps logic type-safe.

### Example 1 – Simple predicate

**Scenario:**  
Rate limit should only be active when a test user is being used, for example when doing bulkimports of test data.

```csharp
.AddPipelineBehaviour(typeof(RateLimitBehaviour<,>))
    .WhenRequest<GenerateReportQuery>(static query => query.User.IsTestUser);
```

---

### Example 2 – Predicate using IServiceProvider

**Scenario:**  
Some feature is only active for certain roles, which is controlled by feature flags.

```csharp
.AddPipelineBehaviour(typeof(FeatureToggleBehaviour<,>))
    .WhenRequest<CreateUserCommand>(static (cmd, sp) =>
    {
        var featureFlags = sp.GetRequiredService<IFeatureFlags>();
        return featureFlags.IsEnabled("BetaUserFlow") && cmd.UserRole == UserRoles.BetaTester;
    });
```

> **Real-world usage:**  
> Ideal for *feature flags*, customer segmentation, or conditional behaviour based on external config.

---

## `UnlessRequestIs<T>`

Opposite of `WhenRequestIs<T>` – **skip this behaviour** for that type, run for everything else.

**Scenario:**  
You are collecting metrics for everything, but want to exclude *Health checks*.

```csharp
.AddPipelineBehaviour(typeof(MetricsBehaviour<,>))
    .UnlessRequestIs<GetServiceHealthQuery>();
```

> **Real-world usage:**  
> Keeps observability clean by excluding noisy background pings.

---

## `UnlessRequest<T>(predicate)`

Skip the behaviour only if a specific type **and** condition match.

**Scenario:**  
Validation is always run, except for system generated users.

```csharp
.AddPipelineBehaviour(typeof(ValidationBehaviour<,>))
    .UnlessRequest<CreateUserCommand>(static cmd => cmd.UserName.StartsWith("System_"));
```

> **Real-world usage:**  
> Useful when you have exceptions to rules – like system accounts, internal services, or test data.

---

## Summary of Usage

| Extension             | Use case |
|----------------------|----------|
| `WhenRequestIs<T>`   | Run **only for one specific type**. |
| `WhenRequest<T>`     | Run **only for one type** when the **predicate is true**. |
| `UnlessRequestIs<T>` | Run **for all except** this one type. |
| `UnlessRequest<T>`   | Run **for all except** when request is this type and **predicate is true**. |

---

## Complete example – Real e-commerce pipeline

This is a realistic configuration for an e-commerce system.

```csharp
builder.Services
    .AddDispatcher()
    .AddHandlers()

    // Audit logs for all, except health checks
    .AddPipelineBehaviour(typeof(AuditBehaviour<,>))
        .Exclude<GetServiceHealthQuery>()

    // Rate limiting – applies only when premium feature isn't enabled
    .AddPipelineBehaviour(typeof(RateLimitBehaviour<,>))
        .WhenRequest<CreateOrderCommand>(static (cmd, sp) =>
        {
            var featureFlags = sp.GetRequiredService<IFeatureFlags>();
            return !featureFlags.IsEnabled("UnlimitedOrders") && cmd.TotalAmount > 1000;
        })

    // Extra logging for sensitive reports
    .AddPipelineBehaviour(typeof(LoggingBehaviour<,>))
        .Include<GenerateSalesReportQuery>()

    // Validation – skip for system-generated accounts
    .AddPipelineBehaviour(typeof(ValidationBehaviour<,>))
        .UnlessRequest<CreateUserCommand>(static cmd => cmd.UserName.StartsWith("System_"));
```

### Result
- Audit logs everything **except** health checks.  
- Rate limiting applies **only** when UnlimitedOrders is off and total is above 1000.  
- Sensitive reports get extra logging without affecting others.  
- Validation runs for everyone **except** system-generated accounts.


## Advanced combinator: `OtherwiseAll`

This is a **fallback** helper that mirror the behaviour verified in the test suite.  
Assume a typical dispatch set (as used in tests):

- Commands: `CreateUserCommand`, `UpdateUserCommand`
- Queries:  `GetUserQuery`, `GetServiceHealthQuery`

### `OtherwiseAll()`
Attach this **after** a conditional (`When` or `Unless`) to say:
> If the conditional does **not** match, then run the behaviour for **all** requests.

```csharp
.AddPipelineBehaviour(typeof(LoggingBehaviour<,>))
    .Include<GetUserQuery>()     // preferred scope
    .When(_ => IsLowTraffic())   // try this first
    .OtherwiseAll();             // else: apply to ALL requests
```

- If `IsLowTraffic()` is `true`: runs **only** for `GetUserQuery` (1 query in tests).
- If `IsLowTraffic()` is `false`: runs for **all** four requests.

This matches tests:
- `Include + When(true) + OtherwiseAll()` → hits for included type only.
- `Include + When(false) + OtherwiseAll()` → hits for all.

---

## Benchmarks

MediatR is a great library and widely used in .NET applications. Orbitra targets similar scenarios but focuses specifically on compile-time dispatch and performance-critical workloads. The following benchmarks show typical differences in execution time and memory allocation.

We ran benchmarks using [BenchmarkDotNet](https://benchmarkdotnet.org/):
- **No pipeline** – basic dispatch with no extra behaviours
- **One pipeline behaviour**
- **Three pipeline behaviours**
- **Nine pipeline behaviours**

> **Machine specs:**
> - .NET 9.0
> - Windows 11
> - AMD Ryzen 7 4700U with Radeon Graphics 2.00GHz, 1 CPU, 8 logical and 8 physical cores

### Results (without predicates)

Where every Orbitra pipeline behaviour is using the same setup as MediatR, i.e runs for all requests with no evaluating predicates.

#### Performance (Mean Execution Time)

| Scenario                      | Orbitra (ns) | MediatR (ns) | Improvement       |
|------------------------------|----------------|--------------|-------------------|
| **No pipeline**    | 22.89          | 89.55        | **~ 3.91× faster**   |
| **One pipeline**   | 36.19         | 189.42       | **~ 5.24× faster**   |
| **Three pipelines** | 135.94         | 311.61       | **~ 2.29× faster**   |
| **Nine pipelines** | 538.03         | 938.70       | **~ 1.75× faster**   |


#### Memory Usage

| Scenario                      | Orbitra (B) | MediatR (B) | Absolute Difference (B) | Difference |
|------------------------------|---------------|-------------|--------------------------|------------|
| **No pipeline**    | 96           | 288         | 192                      | **-66.7%**   |
| **One pipeline**   | 200           | 600         | 400                      | **-66.7%**   |
| **Three pipelines** | 168           | 960         | 792                      | **-82.5%**   |
| **Nine pipelines** | 960           | 2552         | 1592                      | **-62.4%**   |


![Benchmarks](docs/images/benchmarks.png)

---

### Results (with predicates)

Where every Orbitra pipeline behaviour is using the following setup, which means that every request is evaluating the predicate at runtime, which should generate a slower result than Mediatr when the amount of pipelines is increasing.

> Note: this is a extreme case, in a real world example normally not every pipeline behaviour is registered with this maximum setup.

```csharp
.EnabledWhen((_, _, _) => true)
.IncludeQueries()
.When((_, _, _) => true)
.OtherwiseAll();
```

#### Performance (Mean Execution Time)

| Scenario                | Orbitra (ns) | MediatR (ns) | Relative Result |
|------------------------|--------------:|--------------:|-----------------|
| **One pipeline**       | 102.56        | 186.65        | **~1.82× faster** |
| **Three pipelines**    | 240.32        | 295.10        | **~1.23× faster** |
| **Nine pipelines**     | 967.80        | 904.42        | **MediatR ~6.5% faster** |

Orbitra is consistently faster for 0–3 pipelines.  
At 9 pipelines, MediatR becomes slightly faster, but Orbitra still allocates far less memory.

#### Memory Usage

| Scenario                | Orbitra (B) | MediatR (B) | Absolute Difference (B) | Reduction |
|------------------------|-------------:|-------------:|-------------------------:|----------|
| **One pipeline**       | 160          | 600          | 440                      | **-73.3%** |
| **Three pipelines**    | 232          | 960          | 728                      | **-75.8%** |
| **Nine pipelines**     | 960          | 2552         | 1592                     | **-62.4%** |

Orbitra consistently uses dramatically less memory, even when MediatR becomes faster at extreme pipeline counts.

![Benchmarks](docs/images/benchmarks_predicates.png)

---

### Results (with async predicates)

Where every Orbitra pipeline behaviour is using the following setup, which means that every request is evaluating the async predicate at runtime, which should generate a slower result than Mediatr when the amount of pipelines is increasing.

> Note: this is a extreme case, in a real world example normally not every pipeline behaviour is registered with this maximum setup.

```csharp
.EnabledWhen((_, _, _) => Task.FromResult(true))
.IncludeQueries()
.When((_, _, _) => Task.FromResult(true))
.OtherwiseAll();
```

###### Performance (Mean Execution Time)

| Scenario             | Orbitra (ns) | MediatR (ns) | Relative Result |
|---------------------|-------------:|-------------:|-----------------|
| **One pipeline**    | 141.36       | 191.36       | **~1.35× faster** |
| **Three pipelines** | 342.59       | 300.98       | **MediatR ~12% faster** |
| **Nine pipelines**  | 1,268.94     | 937.72       | **MediatR ~26% faster** |

Orbitra is faster when pipeline depth is low (0–1).  
At deeper pipelines (3+), MediatR becomes faster in raw execution time — but Orbitra remains far more memory-efficient.

#### Memory Usage

| Scenario             | Orbitra (B) | MediatR (B) | Absolute Difference (B) | Reduction |
|---------------------|------------:|------------:|-------------------------:|----------|
| **One pipeline**    | 160         | 600         | 440                      | **-73.3%** |
| **Three pipelines** | 232         | 960         | 728                      | **-75.8%** |
| **Nine pipelines**  | 960         | 2,552       | 1,592                    | **-62.4%** |

Even where MediatR becomes faster at higher pipeline counts, Orbitra continues to allocate **2–4× less memory** — which matters heavily under load, parallelism, and real-world message throughput.

![Benchmarks](docs/images/benchmarks_async_predicates.png)

---

## Contributing

We welcome issues and PRs! Please read:

- **[CONTRIBUTING](./CONTRIBUTING.md)** for workflow, coding standards and checklist  
- **[CLA](./CLA.md)** — before a PR is merged, each contributor must acknowledge the CLA by adding:

> `I have read and agree to the Orbitra CLA in CLA.md`

in the **PR description** or as a **PR comment** (this serves as an electronic signature).

The repository enforces this via CI checks on PRs targeting protected branches `main`, `dev`, and `release/*`.

---

## License

Copyright © 2025 Robin Hörnkvist.

- Code is licensed under **Apache License 2.0** — see **[LICENSE](./LICENSE)**  
- Attribution and third-party notices — see **[NOTICE](./NOTICE)**

---

## Where to next?

- Browse **samples/**:
  - [`samples/Orbitra.ConsoleSample`](./samples/Orbitra.ConsoleSample/) — pure Core, tiny custom container
  - [`samples/Orbitra.MinimalApiSample`](./samples/Orbitra.MinimalApiSample/) — ASP.NET Core with Microsoft DI adapter
- Explore **src/**:
  - [`src/Orbitra`](./src/Orbitra/) — Core (dispatcher + pipeline engine)
  - [`src/Orbitra.Abstractions`](./src/Orbitra.Abstractions/) — runtime contracts
  - [`src/Orbitra.DependencyInjection.Microsoft`](./src/Orbitra.DependencyInjection.Microsoft/) — IServiceCollection adapter + generator-added DI extensions
