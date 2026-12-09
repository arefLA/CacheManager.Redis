using System;
using CacheManager.Redis.Interfaces;
using CacheManager.Redis.Services;
using Microsoft.Extensions.Caching.StackExchangeRedis;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CacheManager.Redis.Extensions
{
    public static class Setup
    {
        public static IServiceCollection AddRedisCacheManager(
            this IServiceCollection services,
            string? connectionString,
            Action<RedisCacheManagerOptions>? configure = null)
        {
            return Register(services, connectionString, new RedisCacheManagerOptions(), configure);
        }

        // configure has no default value here: with one, AddRedisCacheManager(connectionString) would be ambiguous.
        [Obsolete("Use RedisCacheManagerOptions")]
        public static IServiceCollection AddRedisCacheManager(
            this IServiceCollection services,
            string? connectionString,
            Action<RedisCacheMangerOptions>? configure)
        {
            return Register(services, connectionString, new RedisCacheMangerOptions(), configure);
        }

        private static IServiceCollection Register<TOptions>(
            IServiceCollection services,
            string? connectionString,
            TOptions cacheManagerOptions,
            Action<TOptions>? configure)
            where TOptions : RedisCacheManagerOptions
        {
            ArgumentGuard.ThrowIfNullOrWhiteSpace(connectionString);

            configure?.Invoke(cacheManagerOptions);

            services.AddStackExchangeRedisCache(redisOptions =>
            {
                redisOptions.Configuration = connectionString;

                if (!string.IsNullOrWhiteSpace(cacheManagerOptions.InstanceName))
                {
                    redisOptions.InstanceName = cacheManagerOptions.InstanceName;
                }
            });

            services.AddSingleton<IRedisDistributedCache>(provider =>
            {
                var cacheOptions = provider.GetRequiredService<IOptions<RedisCacheOptions>>();
                return new RedisDistributedCache(
                    cacheOptions,
                    cacheManagerOptions.SerializerOptions,
                    cacheManagerOptions.DefaultCacheOptions)
                {
                    ThrowOnSubclassDataLoss = cacheManagerOptions.ThrowOnSubclassDataLoss
                };
            });

            if (cacheManagerOptions.CustomImplementation is not null &&
                cacheManagerOptions.CustomImplementation.IsAssignableToGenericType(typeof(IRedisCacheManager<>)))
            {
                services.AddScoped(typeof(IRedisCacheManager<>), cacheManagerOptions.CustomImplementation);
            }
            else
            {
                services.AddScoped(typeof(IRedisCacheManager<>), typeof(RedisCacheManager<>));
            }

            return services;
        }
    }
}