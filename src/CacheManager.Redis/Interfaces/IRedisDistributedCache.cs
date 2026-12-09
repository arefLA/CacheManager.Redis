using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;

namespace CacheManager.Redis.Interfaces
{
    public interface IRedisDistributedCache : IDistributedCache
    {
        JsonSerializerOptions? SerializerOptions { get; }
        DistributedCacheEntryOptions? CacheOptions { get; }

        /// <summary>
        /// See <see cref="RedisCacheManagerOptions.ThrowOnSubclassDataLoss"/>.
        /// A wrapper around another <see cref="IRedisDistributedCache"/> must return that instance's value.
        /// Otherwise the default, false, silently turns the check off.
        /// </summary>
        bool ThrowOnSubclassDataLoss => false;
    }
}