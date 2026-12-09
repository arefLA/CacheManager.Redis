using System;
using System.Linq;
using System.Text.Json;
using CacheManager.Redis.Extensions;
using CacheManager.Redis.Interfaces;
using CacheManager.Redis.Services;
using CacheManager.Redis.Tests.Fakers;
using FluentAssertions;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.StackExchangeRedis;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace CacheManager.Redis.Tests.Extensions
{
    public sealed class SetupTests
    {
        [Fact]
        public void
            AddRedisCacheManager_ShouldAddRedisDistributedCacheServiceAsSingleton_WhenCalledOnAServiceCollection()
        {
            // Arrange
            var serviceCollection = new ServiceCollection();
            
            // Act
            serviceCollection.AddRedisCacheManager("connectionString");
            var result =
                serviceCollection.FirstOrDefault(service => service.ServiceType == typeof(IRedisDistributedCache));

            
            // Assert
            result.Should().NotBeNull();
            result!.Lifetime.Should().Be(ServiceLifetime.Singleton);
        }
        
        [Fact]
        public void
            AddRedisCacheManager_ShouldAddRedisCacheManagerAsScoped_WhenCalledOnAServiceCollection()
        {
            // Arrange
            var serviceCollection = new ServiceCollection();
            
            // Act
            serviceCollection.AddRedisCacheManager("connectionString");
            var result =
                serviceCollection.FirstOrDefault(service => service.ServiceType == typeof(IRedisCacheManager<>));

            
            // Assert
            result.Should().NotBeNull();
            result!.Lifetime.Should().Be(ServiceLifetime.Scoped);
            result.ImplementationType.Should().Be(typeof(RedisCacheManager<>));
        }
        
        [Fact]
        public void
            AddRedisCacheManager_ShouldAddCustomCacheManagerAsScoped_WhenCalledOnAServiceCollection_WithACustomCacheManager()
        {
            // Arrange
            var serviceCollection = new ServiceCollection();
            
            // Act
            serviceCollection.AddRedisCacheManager("connectionString", options =>
            {
                options.CustomImplementation = typeof(FakeCustomCacheManager<>);
            });
            var result =
                serviceCollection.FirstOrDefault(service => service.ServiceType == typeof(IRedisCacheManager<>));

            
            // Assert
            result.Should().NotBeNull();
            result!.Lifetime.Should().Be(ServiceLifetime.Scoped);
            result.ImplementationType.Should().Be(typeof(FakeCustomCacheManager<>));
        }

        [Fact]
        public void AddRedisCacheManager_ShouldPassConfiguredOptions_ToRedisDistributedCache()
        {
            // Arrange
            var serializerOptions = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
            var cacheOptions = new DistributedCacheEntryOptions { SlidingExpiration = TimeSpan.FromMinutes(5) };
            var services = new ServiceCollection();

            // Act
            services.AddRedisCacheManager("connectionString", options =>
            {
                options.SerializerOptions = serializerOptions;
                options.DefaultCacheOptions = cacheOptions;
            });

            using var provider = services.BuildServiceProvider();

            var distributedCache = provider.GetRequiredService<IRedisDistributedCache>();

            // Assert
            distributedCache.SerializerOptions.Should().Be(serializerOptions);
            distributedCache.CacheOptions.Should().Be(cacheOptions);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void AddRedisCacheManager_ShouldPassThrowOnSubclassDataLoss_ToRedisDistributedCache(bool value)
        {
            // Arrange
            var services = new ServiceCollection();

            // Act
            services.AddRedisCacheManager("connectionString", options => options.ThrowOnSubclassDataLoss = value);

            using var provider = services.BuildServiceProvider();

            // Assert
            provider.GetRequiredService<IRedisDistributedCache>().ThrowOnSubclassDataLoss.Should().Be(value);
        }

        [Fact]
        public void AddRedisCacheManager_ShouldApplyOptions_WhenLambdaUsesRedisCacheManagerOptions()
        {
            // Arrange
            var services = new ServiceCollection();

            // Act
            services.AddRedisCacheManager("connectionString",
                (RedisCacheManagerOptions options) => options.InstanceName = "app:");

            using var provider = services.BuildServiceProvider();

            // Assert
            provider.GetRequiredService<IOptions<RedisCacheOptions>>().Value.InstanceName.Should().Be("app:");
        }

        [Fact]
        public void AddRedisCacheManager_ShouldUseTheNewOptionsType_WhenCalledWithAPlainLambda()
        {
            // Arrange
            var services = new ServiceCollection();
            Type? optionsType = null;

            // Act
            services.AddRedisCacheManager("connectionString", options => optionsType = options.GetType());

            // Assert
            optionsType.Should().Be(typeof(RedisCacheManagerOptions));
        }

        [Fact]
        public void AddRedisCacheManager_ShouldRegisterTheDefaultManager_WhenConfigureIsNull()
        {
            // Arrange
            var services = new ServiceCollection();

            // Act
            services.AddRedisCacheManager("connectionString", null);

            // Assert
            services.Single(service => service.ServiceType == typeof(IRedisCacheManager<>))
                .ImplementationType.Should().Be(typeof(RedisCacheManager<>));
        }

#pragma warning disable CS0618 // the old name must keep working until it is removed
        [Fact]
        public void AddRedisCacheManager_ShouldRegisterTheDefaultManager_WhenObsoleteConfigureIsNull()
        {
            // Arrange
            var services = new ServiceCollection();
            Action<RedisCacheMangerOptions>? configure = null;

            // Act
            services.AddRedisCacheManager("connectionString", configure);

            // Assert
            services.Single(service => service.ServiceType == typeof(IRedisCacheManager<>))
                .ImplementationType.Should().Be(typeof(RedisCacheManager<>));
        }

        [Fact]
        public void AddRedisCacheManager_ShouldApplyAllOptions_WhenGivenAnObsoleteActionVariable()
        {
            // Arrange
            var serializerOptions = new JsonSerializerOptions();
            var cacheOptions = new DistributedCacheEntryOptions { SlidingExpiration = TimeSpan.FromMinutes(5) };
            var services = new ServiceCollection();
            Action<RedisCacheMangerOptions> configure = options =>
            {
                options.SerializerOptions = serializerOptions;
                options.DefaultCacheOptions = cacheOptions;
                options.CustomImplementation = typeof(FakeCustomCacheManager<>);
            };

            // Act
            services.AddRedisCacheManager("connectionString", configure);

            using var provider = services.BuildServiceProvider();
            var distributedCache = provider.GetRequiredService<IRedisDistributedCache>();

            // Assert
            distributedCache.SerializerOptions.Should().BeSameAs(serializerOptions);
            distributedCache.CacheOptions.Should().BeSameAs(cacheOptions);
            services.Single(service => service.ServiceType == typeof(IRedisCacheManager<>))
                .ImplementationType.Should().Be(typeof(FakeCustomCacheManager<>));
        }

        [Fact]
        public void AddRedisCacheManager_ShouldApplyOptions_WhenLambdaUsesTheObsoleteOptionsName()
        {
            // Arrange
            var services = new ServiceCollection();

            // Act
            services.AddRedisCacheManager("connectionString",
                (RedisCacheMangerOptions options) => options.InstanceName = "app:");

            using var provider = services.BuildServiceProvider();

            // Assert
            provider.GetRequiredService<IOptions<RedisCacheOptions>>().Value.InstanceName.Should().Be("app:");
        }

        [Fact]
        public void AddRedisCacheManager_ShouldNotCallConfigure_WhenObsoleteOverloadGetsABlankConnectionString()
        {
            // Arrange
            var services = new ServiceCollection();
            var called = false;

            // Act
            Action act = () => services.AddRedisCacheManager(" ", (RedisCacheMangerOptions _) => called = true);

            // Assert
            act.Should().Throw<ArgumentException>().WithParameterName("connectionString");
            called.Should().BeFalse();
        }
#pragma warning restore CS0618

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void AddRedisCacheManager_ShouldThrow_WhenConnectionStringIsNullOrWhitespace(string? input)
        {
            // Arrange
            var serviceCollection = new ServiceCollection();

            // Act
            Action act = () => serviceCollection.AddRedisCacheManager(input);

            // Assert
            act.Should().Throw<ArgumentException>().WithParameterName("connectionString");
        }

        [Fact]
        public void AddRedisCacheManager_ShouldThrowArgumentNullException_WhenConnectionStringIsNull()
        {
            // Arrange
            var serviceCollection = new ServiceCollection();

            // Act
            Action act = () => serviceCollection.AddRedisCacheManager(null);

            // Assert
            act.Should().ThrowExactly<ArgumentNullException>().WithParameterName("connectionString");
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void AddRedisCacheManager_ShouldKeepTheEmptyMessage_WhenConnectionStringIsBlank(string input)
        {
            // Arrange
            var serviceCollection = new ServiceCollection();

            // Act
            Action act = () => serviceCollection.AddRedisCacheManager(input);

            // Assert
            act.Should().Throw<ArgumentException>().WithMessage("Required input connectionString was empty.*");
        }
    }
}