# Changelog

All notable changes to CacheManager.Redis are documented here.
Versions follow [Semantic Versioning](https://semver.org/).

---

## [2.4.0] — 2026-12-09

### Added
- `RedisCacheManagerOptions`, the correctly spelled options class.
- `ThrowOnSubclassDataLoss` option, off by default. When on, storing a subclass that isn't listed with a named `[JsonDerivedType]` (for example a `Dog` in an `IRedisCacheManager<Animal>`) throws an `InvalidOperationException` and stores nothing, even if the subclass adds no data. Collection, dictionary, `object` and custom converter managers are not checked. `IRedisDistributedCache` has a matching member that defaults to `false`.

### Changed
- `Microsoft.Extensions.Caching.StackExchangeRedis` is now 8.0.34 on `net8.0` and 10.0.16 on `net10.0` (was 8.0.11 on both). This also raises the `Microsoft.Extensions.*` packages it depends on. If restore fails with NU1605, raise or remove your own reference to the package named in the error.
- Removed the `Ardalis.GuardClauses` dependency. Argument checks throw the same exception types, parameter names and messages as before. If your app used `Guard.Against` only because this package brought it in, add `Ardalis.GuardClauses` to your project.
- F# only: `fun o -> ...` in `AddRedisCacheManager` no longer compiles (FS0041). Add the type: `fun (o: RedisCacheManagerOptions) -> ...`.

### Fixed
- The `GetOrSetAsync` subclass error suggested `[JsonDerivedType]` without a name, which doesn't read the subclass back. The message and docs now show `[JsonDerivedType(typeof(Dog), "dog")]`, and the nameless form is rejected on the first call instead of the second. If you used the nameless form, remove the affected cache keys after adding a name: data cached without one still reads back as the base class, or throws a `NotSupportedException` if the base is abstract or an interface.

### Deprecated
- `RedisCacheMangerOptions` is marked `[Obsolete]` (warning CS0618) but still works. If your code names it, use `RedisCacheManagerOptions`. C# lambdas such as `options => ...` don't change.

### Internal
- Building no longer creates a NuGet package; only `dotnet pack` does. `dotnet pack` now also works on a clean checkout. The package contents don't change.
- 47 new tests (130 total, on net8.0 and net10.0).

---

## [2.3.1] — 2026-11-07

### Fixed
- `GetOrSetAsync` gave warning CS8619 when the factory returned `Task<T>` (non-nullable), which is the common case. It is now generic (`GetOrSetAsync<TResult>`), and the result type follows the factory: `Task<T>` gives `T`, `Task<T?>` gives `T?`. Calling code doesn't change.
- `GetOrSetAsync` silently skipped the cache on every call when the factory returned a subclass of `T` that couldn't be read back as that subclass. It now throws an `InvalidOperationException` on the first call, before anything is cached, and the message explains the fix (use a manager for the subclass, or mark the base class with `[JsonDerivedType]`). Subclasses marked with `[JsonDerivedType]` are cached and read back correctly.
- `GetOrSetAsync` also throws a clear `InvalidOperationException` when the key already holds a different subclass.

### Changed
- Custom `IRedisCacheManager<T>` implementations and decorators must update the `GetOrSetAsync` signature (see the README "Upgrading to 2.3.1" note). Callers compiled against 2.3.0 need a recompile.

### Internal
- The subclass check uses the serializer's cached type info, so it costs no extra reflection after the first call.
- 7 new tests (83 total, on net8.0 and net10.0).

---

## [2.3.0] — 2026-11-07

### Added
- `GetOrSetAsync(key, factory, options?, cancellationToken)` on `IRedisCacheManager<T>`: returns the cached value, or calls the factory, caches the result and returns it, in one call. A corrupt cached value is treated as a miss; a `null` factory result is not cached.
- `TryRemoveAsync` and `TryRefreshAsync`: async versions of `TryRemove` / `TryRefresh` that return `false` for a null or whitespace key instead of throwing.
- The NuGet package now declares the MIT license (`PackageLicenseExpression`), fixing the "License missing" warning.

### Changed
- `IRedisCacheManager<T>` has three new members. If you have your own implementation or decorator, add `GetOrSetAsync`, `TryRemoveAsync` and `TryRefreshAsync` (a decorator can delegate them to the inner instance).
- Package copyright now reads "Copyright (c) 2024 Aref Nozarpour" (was a URL).

### Internal
- Shared the cache-options fallback logic in `RedisCacheManager` (one helper instead of three copies). No behaviour change.
- Fixed copy-pasted `<returns>` XML docs on the sync `Try*` methods.
- 19 new tests (76 total, on net8.0 and net10.0).

---

## [2.2.0] — 2026-06-18

### Added
- Multi-targeting: the package now ships for `net8.0` and `net10.0` (previously `net8.0` only), expanding support for projects on the latest .NET.

### Changed
- `AddRedisCacheManager(connectionString)` now accepts a nullable `string?` and guards internally — throwing a clear `ArgumentException` at registration instead of a `NullReferenceException` when the connection string is null. Source-compatible for existing callers.
- NuGet listing metadata: clearer package description and expanded tags for discoverability.

### Fixed
- `Set(key, entity, options)` now throws `ArgumentNullException` for a null key (was `ArgumentException`), matching the documented interface contract.

### Internal
- Test corrections: fixed an async empty-key test that called the wrong method, renamed two tests that referenced "Refresh" but asserted Remove, and added an async corrupt-payload deserialization test.
- Sample: marked `Book.Name` as `required` to clear a CS8618 warning.

---

## [2.1.2] — 2026-05-24

### Fixed
- README: dropped incorrect `net6.0` target claim; package targets `net8.0` only as before (MIS-1).
- README: removed dead link to `docs/performance-and-observability.md` (BUG-4).
- README: removed dead link to `Sample/Sample.http` (file was deleted earlier in v2.1.0 cleanup) (N-1).
- README: corrected the `LoggingCacheManager<T>` decorator example, which caused a circular DI exception at runtime. Rewritten to use [Scrutor](https://github.com/khellang/Scrutor)'s `Decorate` extension (MIS-3).
- `IRedisCacheManager<T>.GetAsync` XML documentation: corrected the "return false" remark (copy-pasted from `TryGet`) to "Returns null" (MIS-2).
- CHANGELOG: corrected v1.3.0 and v2.1.0 entries that referenced a `[Cacheable]` action filter and `FromModel` / `FromRouteOrQuery` key sources that were never released. The work exists on an unmerged feature branch and is not part of any shipped version (BUG-3).

### Internal
- `.gitignore`: ignore `.DS_Store` globally to keep `git status` clean on macOS.

---

## [2.1.1] — 2026-02-13

### Fixed
- Typo in README for `TryGetAsync` operation description.

---

## [2.1.0] — 2026-02-13

### Changed
- Refactored `RedisCacheManager<T>` to a `sealed` class using a primary constructor.
- Switched serialization to `JsonSerializer.SerializeToUtf8Bytes` / `JsonSerializer.Deserialize<T>(byte[])`, avoiding intermediate string allocations.
- Hardened `TypeExtensions.IsAssignableToGenericType` against null `BaseType` traversal.
- Adjusted `AddRedisCacheManager` registration so `IRedisCacheManager<T>` is registered as scoped and the underlying `IRedisDistributedCache` as singleton (carrying serializer/options metadata).

### Internal
- Major README rewrite covering installation, registration, API usage, decorators, sample, and testing.
- Expanded unit-test coverage across `RedisCacheManager`, `Setup`, and `Helpers` (new `HelpersTests.cs`).
- Sample project cleanup: controller updates, `Sample.http` removed, `appsettings.Development.json` simplified.

---

## [2.0.0] — 2024-11-22

### Changed
- **Breaking:** Upgraded target framework to `net8.0`. `net6.0` support retained.
- Updated `Ardalis.GuardClauses` dependency to v5.
- Internal refactor and optimization pass on `RedisCacheManager` and `RedisDistributedCache`.

### Internal
- Tests updated to reflect .NET 8 and updated guard clause API.

---

## [1.4.0] — 2024-11-20

### Fixed
- Fixed session cache scope registration — `IRedisCacheManager<T>` was incorrectly registered as singleton in some configurations.
- Fixed `MethodNotFoundException` caused by Ardalis.GuardClauses API change in v5.

### Changed
- Updated to .NET 8 and `Ardalis.GuardClauses` v5.

---

## [1.3.0] — 2024-05-11

### Added
- `TrySet(key, entity)` and `TrySet(key, entity, options)` — non-throwing write variants returning `bool`.
- `TryRefresh(key)` — non-throwing refresh variant returning `bool`.
- `TryRemove(key)` — non-throwing remove variant returning `bool`.
- `Helpers.HasValue` string extension method.

### Changed
- `Set` / `SetAsync` / `Refresh` / `RefreshAsync` / `Remove` / `RemoveAsync` now consistently throw `ArgumentNullException` for null keys and `ArgumentException` for empty/whitespace keys, via `Ardalis.GuardClauses`.

### Internal
- Expanded null-key and guard-clause test coverage across the API surface.
- Added repository `.gitignore`.

---

## [1.2.0] — 2024-05-07

### Internal
- README improvements and clarifications.

---

## [1.1.0] — 2024-05-05

### Added
- `HasValue` extension method on cache results.
- `TryGet` returns `false` (instead of throwing) when the key is null or whitespace.
- `TryGetAsync` returns `null` (instead of throwing) when the key is null or whitespace.

### Fixed
- Fixed custom `IRedisCacheManager<T>` implementation initialization bug.

### Internal
- Added unit tests for null-key and edge-case behavior.
- Added `Ardalis.GuardClauses` for null argument handling.

---

## [1.0.0] — initial release

### Added
- `IRedisCacheManager<T>` — strongly-typed get/set/remove interface over `IDistributedCache`.
- `IRedisDistributedCache` — wrapper carrying serializer and options metadata.
- `AddRedisCacheManager` extension for DI registration in ASP.NET Core.
- System.Text.Json serialization with configurable `JsonSerializerOptions`.
- Configurable default `DistributedCacheEntryOptions`.
- Custom implementation support via `options.CustomImplementation`.
- Sample ASP.NET Core project.
