using System;
using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;

namespace CacheManager.Redis
{
    public class RedisCacheManagerOptions
    {
        public string? InstanceName { get; set; } = null;
        public JsonSerializerOptions? SerializerOptions { get; set; } = null;
        public DistributedCacheEntryOptions? DefaultCacheOptions { get; set; } = null;
        public Type? CustomImplementation { get; set; } = null;

        /// <summary>
        /// When true, storing a subclass that isn't listed on the manager's type with a named <c>[JsonDerivedType]</c> throws
        /// an <see cref="InvalidOperationException"/>, even if the subclass adds no data. Generated proxies are judged by their
        /// base class, but a proxy of a listed subclass is stored only when the manager's type uses
        /// <c>FallBackToNearestAncestor</c>; otherwise the write throws. Only the stored value itself is checked, not its
        /// properties or list items. Managers for collections, dictionaries, <c>object</c> or a type with a custom converter
        /// are not checked, so data can still be lost there.
        /// A <see cref="CustomImplementation"/> gets this check only if it uses <c>RedisCacheManager&lt;T&gt;</c>.
        /// Default is false.
        /// </summary>
        public bool ThrowOnSubclassDataLoss { get; set; }
    }
}
