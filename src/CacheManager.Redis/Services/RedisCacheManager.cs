using System;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using System.Threading;
using System.Threading.Tasks;
using CacheManager.Redis.Extensions;
using CacheManager.Redis.Interfaces;
using Microsoft.Extensions.Caching.Distributed;

namespace CacheManager.Redis.Services
{
    public sealed class RedisCacheManager<TEntity>(IRedisDistributedCache cache) : IRedisCacheManager<TEntity>
        where TEntity : class
    {
        private static readonly JsonSerializerOptions DefaultSerializerOptions = new(JsonSerializerDefaults.General);

        public bool TryGet(string key, out TEntity? response)
        {
            response = null;
            if (!key.HasValue()) return false;
            
            var cachedResponse = cache.Get(key);
            if (cachedResponse == null) return false;

            response = Deserialize(cachedResponse);
            return response is not null;
        }

        public async Task<TEntity?> GetAsync(string key, CancellationToken cancellationToken = default)
        {
            if (!key.HasValue()) return null;
            
            var cachedResponse = await cache.GetAsync(key, cancellationToken);
            return cachedResponse is null ? null : Deserialize(cachedResponse);
        }

        public async Task<TResult> GetOrSetAsync<TResult>(string key, Func<CancellationToken, Task<TResult>> factory,
            DistributedCacheEntryOptions? options = null, CancellationToken cancellationToken = default)
            where TResult : TEntity?
        {
            ArgumentGuard.ThrowIfNullOrWhiteSpace(key);
            ArgumentNullException.ThrowIfNull(factory);
            EnsureCanRoundTrip<TResult>();

            var cachedResponse = await cache.GetAsync(key, cancellationToken);
            if (cachedResponse is not null)
            {
                var cachedEntity = Deserialize(cachedResponse);
                if (cachedEntity is TResult cachedResult) return cachedResult;
                if (cachedEntity is not null)
                    throw new InvalidOperationException(
                        $"The cached value for key '{key}' is {cachedEntity.GetType().Name}, not {typeof(TResult).Name}. " +
                        "Use a different key for each type.");
            }

            var entity = await factory(cancellationToken);
            if (entity is null) return entity;

            await StoreAsync(key, Serialize(entity), options, cancellationToken);

            return entity;
        }

        public void Set(string key, TEntity entity)
        {
            ArgumentGuard.ThrowIfNullOrWhiteSpace(key);

            Store(key, Serialize(entity));
        }

        public bool TrySet(string key, TEntity entity)
        {
            if (!key.HasValue())
                return false;

            Store(key, Serialize(entity));

            return true;
        }

        public void Set(string key, TEntity entity, DistributedCacheEntryOptions options)
        {
            ArgumentGuard.ThrowIfNullOrWhiteSpace(key);

            cache.Set(key, Serialize(entity), options);
        }

        public bool TrySet(string key, TEntity entity, DistributedCacheEntryOptions options)
        {
            if (!key.HasValue())
                return false;
            
            cache.Set(key, Serialize(entity), options);
            return true;
        }

        public Task SetAsync(string key, TEntity entity, CancellationToken cancellationToken = default)
        {
            ArgumentGuard.ThrowIfNullOrWhiteSpace(key);

            return StoreAsync(key, Serialize(entity), null, cancellationToken);
        }

        public Task SetAsync(string key, TEntity entity, DistributedCacheEntryOptions options,
            CancellationToken cancellationToken = default)
        {
            ArgumentGuard.ThrowIfNullOrWhiteSpace(key);
            
            return cache.SetAsync(key, Serialize(entity), options, cancellationToken);
        }

        public void Refresh(string key)
        {
            ArgumentGuard.ThrowIfNullOrWhiteSpace(key);
            
            cache.Refresh(key);
        }

        public bool TryRefresh(string key)
        {
            if (!key.HasValue())
                return false;
            
            cache.Refresh(key);

            return true;
        }

        public Task RefreshAsync(string key, CancellationToken cancellationToken = default)
        {
            ArgumentGuard.ThrowIfNullOrWhiteSpace(key);
            
            return cache.RefreshAsync(key, cancellationToken);
        }

        public async Task<bool> TryRefreshAsync(string key, CancellationToken cancellationToken = default)
        {
            if (!key.HasValue())
                return false;

            await cache.RefreshAsync(key, cancellationToken);

            return true;
        }

        public void Remove(string key)
        {
            ArgumentGuard.ThrowIfNullOrWhiteSpace(key);
            
            cache.Remove(key);
        }

        public bool TryRemove(string key)
        {
            if (!key.HasValue())
                return false;
            
            cache.Remove(key);

            return true;
        }

        public Task RemoveAsync(string key, CancellationToken cancellationToken = default)
        {
            ArgumentGuard.ThrowIfNullOrWhiteSpace(key);
            
            return cache.RemoveAsync(key, cancellationToken);
        }

        public async Task<bool> TryRemoveAsync(string key, CancellationToken cancellationToken = default)
        {
            if (!key.HasValue())
                return false;

            await cache.RemoveAsync(key, cancellationToken);

            return true;
        }
            

        // Stores with the registered default options, or with no options when none are configured.
        private void Store(string key, byte[] payload)
        {
            if (cache.CacheOptions is null)
            {
                cache.Set(key, payload);
            }
            else
            {
                cache.Set(key, payload, cache.CacheOptions);
            }
        }

        // Stores with the given options, else the registered default options, else no options.
        private Task StoreAsync(string key, byte[] payload, DistributedCacheEntryOptions? options,
            CancellationToken cancellationToken)
        {
            var effectiveOptions = options ?? cache.CacheOptions;

            return effectiveOptions is null
                ? cache.SetAsync(key, payload, cancellationToken)
                : cache.SetAsync(key, payload, effectiveOptions, cancellationToken);
        }

        // A subclass result is only safe to cache if the serializer writes and reads it back as that subclass.
        // Otherwise the next read returns a TEntity, so fail on the first call instead of the second.
        private void EnsureCanRoundTrip<TResult>()
        {
            if (typeof(TResult) == typeof(TEntity)) return;

            if (!HasTypeName(GetEntityTypeInfo(), typeof(TResult)))
                throw SubclassDataLoss(typeof(TResult));
        }

        // Opt-in check on the value being written: its runtime type can be a subclass even when its declared type isn't.
        private void EnsureNoDataLoss(TEntity entity)
        {
            if (!cache.ThrowOnSubclassDataLoss || entity is null) return;

            var runtimeType = entity.GetType();
            var type = runtimeType;
            // Generated proxies (such as EF Core lazy loading) add no data of their own.
            if (type.Assembly.IsDynamic && type.BaseType is not null) type = type.BaseType;
            if (type == typeof(TEntity)) return;

            // Collections, dictionaries, object and custom converters are not written member by member.
            var typeInfo = GetEntityTypeInfo();
            if (typeInfo.Kind != JsonTypeInfoKind.Object) return;
            if (!HasTypeName(typeInfo, type)) throw SubclassDataLoss(type);

            // The serializer sees the proxy's own type, which isn't listed, and this setting writes it as TEntity.
            if (type != runtimeType && typeInfo.PolymorphismOptions!.UnknownDerivedTypeHandling ==
                JsonUnknownDerivedTypeHandling.FallBackToBaseType)
                throw new InvalidOperationException(
                    $"IRedisCacheManager<{typeof(TEntity).Name}> can't cache a generated proxy of {type.Name}: " +
                    $"FallBackToBaseType would keep only the {typeof(TEntity).Name} fields. " +
                    $"Use FallBackToNearestAncestor on {typeof(TEntity).Name}, or store a plain {type.Name}.");
        }

        private JsonTypeInfo GetEntityTypeInfo()
        {
            // options.GetTypeInfo is cached per options instance, so this costs no reflection after the first call.
            // MakeReadOnly fills in the default resolver for unused options, as the serializer does on first use.
            var options = cache.SerializerOptions ?? DefaultSerializerOptions;
            options.MakeReadOnly(populateMissingResolver: true);
            return options.GetTypeInfo(typeof(TEntity));
        }

        // Only a [JsonDerivedType] with a name stores the type, which is needed to read the value back as that type.
        private static bool HasTypeName(JsonTypeInfo typeInfo, Type type)
            => typeInfo.PolymorphismOptions?.DerivedTypes
                .Any(d => d.DerivedType == type && d.TypeDiscriminator is not null) == true;

        private static InvalidOperationException SubclassDataLoss(Type type)
            => new(
                $"IRedisCacheManager<{typeof(TEntity).Name}> can't cache {type.Name}: only the {typeof(TEntity).Name} fields would be kept. " +
                $"Use IRedisCacheManager<{type.Name}>, or add or replace this line on {typeof(TEntity).Name}: [JsonDerivedType(typeof({type.Name}), \"{type.Name.ToLowerInvariant()}\")].");

        private TEntity? Deserialize(byte[] bytes)
        {
            try
            {
                return JsonSerializer.Deserialize<TEntity>(bytes, cache.SerializerOptions ?? DefaultSerializerOptions);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        private byte[] Serialize(TEntity entity)
        {
            EnsureNoDataLoss(entity);

            return JsonSerializer.SerializeToUtf8Bytes(entity, cache.SerializerOptions ?? DefaultSerializerOptions);
        }
    }
}