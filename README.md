# ASP.NET Core Redis Cache Manager

A lightweight abstraction over `StackExchange.Redis` that offers strongly-typed caching, consistent serialization via `System.Text.Json`, and ergonomic registration helpers for ASP.NET Core apps.

> ⭐ If this project saves you time, please consider giving it a star.

---

## Table of Contents
1. [Installation](#installation)
2. [Registering the Cache Manager](#registering-the-cache-manager)
3. [Core API Usage](#core-api-usage)
4. [Configuring Options](#configuring-options)
5. [Sample Application](#sample-application)
6. [Testing the Library](#testing-the-library)
7. [Performance & Design Notes](#performance--design-notes)
8. [Roadmap](#roadmap)
9. [Dependencies](#dependencies)

---

## Installation

Install the package from NuGet:

```bash
  dotnet add package CacheManager.Redis
```

Target frameworks: `net8.0`, `net10.0`.

---

## Registering the Cache Manager

Add the manager during service registration (typically in `Program.cs`):

```csharp
using CacheManager.Redis.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRedisCacheManager(
    builder.Configuration.GetConnectionString("Redis"),
    options =>
    {
        options.InstanceName = "sample:"; // optional key prefix
        options.SerializerOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            Converters = { new JsonStringEnumConverter() }
        };
        options.DefaultCacheOptions = new DistributedCacheEntryOptions
        {
            SlidingExpiration = TimeSpan.FromMinutes(30)
        };
        // options.CustomImplementation = typeof(CustomCacheManager<>);
    });
```

This call will:

- Register `StackExchange.Redis` using your connection string.
- Expose `IRedisDistributedCache` as a singleton wrapper that carries serializer/options metadata.
- Register `IRedisCacheManager<T>` as scoped (or a custom implementation if provided).

> **Tip:** The connection string should embed SSL/password settings as needed, e.g. `mycache.redis.cache.windows.net:6380,password=...,ssl=True`.

---

## Core API Usage

Inject `IRedisCacheManager<T>` wherever you need typed access to Redis:

```csharp
public sealed class MainController : ControllerBase
{
    private readonly IRedisCacheManager<Book> _cacheManager;

    public MainController(IRedisCacheManager<Book> cacheManager)
        => _cacheManager = cacheManager;

    [HttpGet("async")]
    public async Task<ActionResult<Book>> GetBookAsync(CancellationToken cancellationToken)
    {
        if (_cacheManager.TryGet("book-key", out var cachedBook) && cachedBook is not null)
        {
            return Ok(cachedBook);
        }

        var book = new Book { Id = 1, Name = "Redis Cache Manager" };
        await _cacheManager.SetAsync(
            "book-key",
            book,
            new DistributedCacheEntryOptions { SlidingExpiration = TimeSpan.FromDays(1) },
            cancellationToken);

        return Ok(book);
    }
}
```

Or do the same in one call with `GetOrSetAsync`. It returns the cached value, or runs your factory, caches the result and returns it:

```csharp
var book = await _cacheManager.GetOrSetAsync(
    "book-key",
    ct => _repository.GetBookAsync(1, ct),
    new DistributedCacheEntryOptions { SlidingExpiration = TimeSpan.FromDays(1) }, // optional
    cancellationToken);
```

If the factory returns `null`, nothing is cached. When you don't pass options, `DefaultCacheOptions` is used.

The factory should return the manager's type (`Book` here). If it is declared to return a subclass that can't be read back (see [Subclasses](#subclasses)), `GetOrSetAsync` throws an `InvalidOperationException` on the first call, before anything is cached.

Available operations:

- `TryGet` / `GetAsync` – read-through access returning `bool` or nullable values.
- `GetOrSetAsync` – get the cached value, or create, cache and return it in one call.
- `Set` / `SetAsync` – write-through storage with optional `DistributedCacheEntryOptions`.
- `TrySet` – best-effort write that returns `false` for invalid keys without throwing.
- `Refresh` / `RefreshAsync` – reset sliding expiration.
- `Remove` / `RemoveAsync` – evict cache entries.
- `TryRefresh` / `TryRefreshAsync` and `TryRemove` / `TryRemoveAsync` – like the above, but return `false` for invalid keys instead of throwing.

Serialization is handled through `System.Text.Json`; you can override serializer settings globally via registration options.

### Subclasses

Values are stored as the manager's type. If you pass a `Dog` to an `IRedisCacheManager<Animal>`, only the `Animal` fields are kept, without an error. To keep everything, either use an `IRedisCacheManager<Dog>`, or list the subclass on the base class **with a name**:

```csharp
[JsonDerivedType(typeof(Dog), "dog")]
public class Animal { /* ... */ }
```

Without the name, the value is read back as an `Animal`. Don't change a name while data using it is still cached.

Once a base class has `[JsonDerivedType]`, list every subclass you store. Storing an unlisted one fails with an exception, unless you set `UnknownDerivedTypeHandling` to a fallback, which can drop data without an error. Generated proxies such as EF Core lazy-loading objects count as unlisted.

Needs version 2.4.0 or later: to get an error instead of losing data, turn on `ThrowOnSubclassDataLoss`:

```csharp
builder.Services.AddRedisCacheManager(connectionString, options => options.ThrowOnSubclassDataLoss = true);
```

Writing a subclass that isn't listed with a name then throws an `InvalidOperationException` and stores nothing, even if the subclass adds no data. Generated proxies are judged by their base class, but a proxy of a listed subclass is stored only if the base class uses `FallBackToNearestAncestor`; otherwise writing it throws. This includes `TrySet`, which returns `false` only for a bad key. Only the value itself is checked, not its properties or list items.

Managers for collections, dictionaries, `object` or a type with a custom converter are not checked. For example, a `PagedList<T> : List<T>` stored through an `IRedisCacheManager<List<T>>` still loses its own properties without an error.

---

## Configuring Options

`RedisCacheManagerOptions` allows you to tailor behaviour:

| Option | Description |
| --- | --- |
| `InstanceName` | Prefix automatically added to every key stored via this manager. Helpful for multi-tenant or shared Redis deployments. |
| `SerializerOptions` | Supply a `JsonSerializerOptions` instance for consistent naming policies, converters, etc. |
| `DefaultCacheOptions` | Provide default `DistributedCacheEntryOptions` so that `Set`/`SetAsync` calls without explicit options still expire. |
| `CustomImplementation` | Replace the default `RedisCacheManager<T>` with your own implementation/decorator. Must implement `IRedisCacheManager<T>`. |
| `ThrowOnSubclassDataLoss` | Needs version 2.4.0 or later. Throw when storing a subclass that isn't listed with a name (see [Subclasses](#subclasses)). Off by default; a `CustomImplementation` gets this check only if it uses `RedisCacheManager<T>`. |

> **Upgrading to 2.4.0:** the options class is now spelled `RedisCacheManagerOptions`. The old `RedisCacheMangerOptions` still works but is obsolete; if your code names it, rename it. A lambda such as `options => ...` needs no change in C#.
>
> **F# users:** `fun o -> ...` is now ambiguous (FS0041). Add the type:
>
> ```fsharp
> services.AddRedisCacheManager("...", fun (o: RedisCacheManagerOptions) -> o.InstanceName <- "app")
> ```

### Custom decorator example

A decorator wraps the default `RedisCacheManager<T>` to add cross-cutting behaviour (logging, metrics, encryption, etc.) without replacing it. Define a class that implements `IRedisCacheManager<T>` and delegates to an inner instance:

```csharp
public sealed class LoggingCacheManager<T> : IRedisCacheManager<T> where T : class
{
    private readonly IRedisCacheManager<T> _inner;
    private readonly ILogger<LoggingCacheManager<T>> _logger;

    public LoggingCacheManager(IRedisCacheManager<T> inner, ILogger<LoggingCacheManager<T>> logger)
    {
        _inner = inner;
        _logger = logger;
    }

    public bool TryGet(string key, out T? response)
    {
        var hit = _inner.TryGet(key, out response);
        _logger.LogDebug("Cache {Result} for {Key}", hit ? "hit" : "miss", key);
        return hit;
    }

    // Delegate every other IRedisCacheManager<T> member to _inner.
}
```

> **Upgrading to 2.3.0:** `IRedisCacheManager<T>` gained `GetOrSetAsync`, `TryRemoveAsync` and `TryRefreshAsync`. If you have your own implementation or decorator, add them (a decorator can simply delegate each one to `_inner`).

> **Upgrading to 2.3.1:** `GetOrSetAsync` is now generic, so a factory returning `Task<T>` no longer gives warning CS8619. Calling code doesn't change. If you have your own implementation or decorator, update its signature:
>
> ```csharp
> public Task<TResult> GetOrSetAsync<TResult>(string key, Func<CancellationToken, Task<TResult>> factory,
>     DistributedCacheEntryOptions? options = null, CancellationToken cancellationToken = default)
>     where TResult : T?
>     => _inner.GetOrSetAsync(key, factory, options, cancellationToken);
> ```

Register it with [Scrutor](https://github.com/khellang/Scrutor)'s `Decorate` extension in your application's startup. Add the `Scrutor` NuGet package to your app (it is not a dependency of `CacheManager.Redis` itself), then:

```csharp
builder.Services.AddRedisCacheManager(connectionString);
builder.Services.Decorate(typeof(IRedisCacheManager<>), typeof(LoggingCacheManager<>));
```

> The `options.CustomImplementation` setting is for *replacing* the default implementation entirely (e.g. a test fake or a fundamentally different backend). Use it instead of Scrutor only when you do not need to delegate to the built-in `RedisCacheManager<T>`.

---

## Sample Application

The `Sample/` folder contains a minimal ASP.NET Core API that exercises the package.

Key endpoints in `Sample/Controllers/MainController.cs`:

- `GET /main/async` – asynchronous read/write with custom expiration.
- `GET /main/sync` – synchronous access using default cache options.
- `POST /main/refresh/{key}` – refresh existing entries.
- `DELETE /main/{key}` – remove entries safely via `TryRemove`.

Update `Sample/appsettings.json` with a valid Redis connection string before running:

```bash
dotnet run --project Sample/Sample.csproj
```

---

## Testing the Library

Unit tests live under `test/CacheManager.Redis.Tests` and target `net8.0` and `net10.0`. They cover:

- Serialization helpers (`SerializeExtensions`, `Helpers.HasValue`).
- Dependency injection setup (`SetupTests`).
- `RedisCacheManager` behaviours (sync/async, get-or-set, error handling, refresh/remove).

Run the suite with:

```bash
dotnet test CacheManager.Redis.sln
```

> Need integration coverage? Spin up a disposable Redis instance (Docker, Azure Cache for Redis emulator, etc.) and add tests under a separate project referencing this library.

---

## Performance & Design Notes

- **Binary serialization** – the cache manager now uses `JsonSerializer.SerializeToUtf8Bytes` / `JsonSerializer.Deserialize` directly, avoiding intermediate `string` allocations.
- **Reusable configuration** – `AddRedisCacheManager` bootstraps `AddStackExchangeRedisCache`, ensuring a single `IConnectionMultiplexer` instance via the built-in provider and registering the `IRedisDistributedCache` wrapper as a singleton.
- **Null safety** – extension helpers guard against null input and no longer throw when `Type.BaseType` is null.
- **Extensibility** – provide custom cache managers or decorators for logging, metrics, encryption, etc., using the built-in options hook.
- **Observability** – collect cache hit/miss metrics and failures by plugging in a decorator (see the **Custom decorator example** above).

---

## Roadmap

- Automatic cache invalidation hooks (e.g., Redis pub/sub or queue listeners).
- Additional backing stores behind the same abstraction (memcached, in-memory fallbacks).
- Optional middleware/filter packages for transparent caching in MVC or minimal APIs.
- Built-in instrumentation helpers (logging, metrics) with opt-in decorators.

Contributions and feature requests are welcome—open an issue to discuss ideas.

---

## Dependencies

- [StackExchange.Redis](https://stackexchange.github.io/StackExchange.Redis/)
- [System.Text.Json](https://learn.microsoft.com/dotnet/api/system.text.json)

---

Happy caching! Feel free to reach out or file issues if you run into problems. Contributions of documentation, tests, and new samples are especially appreciated. 🚀
