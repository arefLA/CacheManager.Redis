#pragma warning disable CS8604
#pragma warning disable CS8625

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using CacheManager.Redis.Interfaces;
using CacheManager.Redis.Services;
using CacheManager.Redis.Tests.Fakers;
using CacheManager.Redis.Tests.Models;
using FluentAssertions;
using Microsoft.Extensions.Caching.Distributed;
using NSubstitute;
using Xunit;

namespace CacheManager.Redis.Tests.Services
{
    public sealed class RedisCacheManagerTests
    {
        [Fact]
        public void TryGet_ShouldReturnTrueAndTheEntity_WhenRedisCacheManagerReturnAValidValue()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            var expectedOut = new SampleObject
            {
                SomeProp = 10
            };
            var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(expectedOut));
            redisDistributedCache.Get("key").Returns(bytes);
            
            // Act
            var result = redisCacheManager.TryGet("key", out var outResult);

            // Assert
            result.Should().BeTrue();
            outResult.Should().BeEquivalentTo(expectedOut);
        }
        
        [Fact]
        public void TryGet_ShouldReturnFalseAndNull_WhenRedisCacheManagerReturnNull()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            byte[]? bytes = null;
            redisDistributedCache.Get("key").Returns(bytes);
            
            // Act
            var result = redisCacheManager.TryGet("key", out var outResult);

            // Assert
            result.Should().BeFalse();
            outResult.Should().BeNull();
        }
        
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void TryGet_ShouldReturnFalseAndNull_WhenKeyIsNullOrEmpty(string? input)
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            byte[]? bytes = null;
            redisDistributedCache.Get(input).Returns(bytes);
            
            // Act
            var result = redisCacheManager.TryGet(input, out var outResult);

            // Assert
            result.Should().BeFalse();
            outResult.Should().BeNull();
        }
        
        [Fact]
        public async Task GetAsync_ShouldReturnTheEntity_WhenRedisCacheManagerReturnAValidValue()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            var expectedOut = new SampleObject
            {
                SomeProp = 10
            };
            var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(expectedOut));
            redisDistributedCache.GetAsync("key").Returns(bytes);
            
            // Act
            var result = await redisCacheManager.GetAsync("key");

            // Assert
            result.Should().BeEquivalentTo(expectedOut);
        }
        
        [Fact]
        public async Task GetAsync_ShouldReturnNull_WhenRedisCacheManagerReturnNull()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            byte[]? bytes = null;
            redisDistributedCache.GetAsync("key").Returns(bytes);
            
            // Act
            var result = await redisCacheManager.GetAsync("key");

            // Assert
            result.Should().BeNull();
        }
        
        [Fact]
        public async Task GetAsync_ShouldReturnNull_WhenKeyIsNull()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            
            // Act
            var actual = await redisCacheManager.GetAsync(null);

            // Assert
            actual.Should().BeNull();
        }
        
        [Fact]
        public async Task GetAsync_ShouldReturnNull_WhenKeyIsEmpty()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            
            // Act
            var actual = await redisCacheManager.GetAsync(string.Empty);

            // Assert
            actual.Should().BeNull();
        }

        [Fact]
        public void Set_ShouldCallRedisDistributedCache_WhenCalled()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            var entity = new SampleObject();
            
            // Act
            redisCacheManager.Set("key", entity);
            
            // Assert
            redisDistributedCache
                .Received(1)
                .Set("key", Arg.Any<byte[]>(), Arg.Any<DistributedCacheEntryOptions>());
        }
        
        [Fact]
        public void Set_ShouldThrowArgumentNullException_WhenKeyIsNull()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            var entity = new SampleObject();
            
            // Act
            Action act = () => redisCacheManager.Set(null, entity);
            
            // Assert
            act.Should().Throw<ArgumentNullException>().WithParameterName("key");
        }
        
                
        [Fact]
        public void Set_ShouldThrowArgumentException_WhenKeyIsEmpty()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            var entity = new SampleObject();

            // Act
            Action act = () => redisCacheManager.Set(string.Empty, entity);

            // Assert
            act.Should().Throw<ArgumentException>()
                .WithParameterName("key")
                .WithMessage("Required input key was empty.*");
        }

        [Fact]
        public void Set_WithOptions_ShouldThrowArgumentNullException_WhenKeyIsNull()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            var entity = new SampleObject();
            var options = new DistributedCacheEntryOptions();

            // Act
            Action act = () => redisCacheManager.Set(null, entity, options);

            // Assert
            act.Should().Throw<ArgumentNullException>().WithParameterName("key");
        }

        [Fact]
        public void Set_WithOptions_ShouldThrowArgumentException_WhenKeyIsEmpty()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            var entity = new SampleObject();
            var options = new DistributedCacheEntryOptions();

            // Act
            Action act = () => redisCacheManager.Set(string.Empty, entity, options);

            // Assert
            act.Should().Throw<ArgumentException>().WithParameterName("key");
        }
        
        [Fact]
        public void TrySet_ShouldCallRedisDistributedCacheAndReturnTrue_WhenCalledWithAKey()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            var entity = new SampleObject();
            
            // Act
            var result = redisCacheManager.TrySet("key", entity);
            
            // Assert
            redisDistributedCache
                .Received(1)
                .Set("key", Arg.Any<byte[]>(), Arg.Any<DistributedCacheEntryOptions>());
            result.Should().BeTrue();
        }
        
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void TrySet_ShouldReturnFalse_WhenKeyIsNullOrEmpty(string? input)
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            var entity = new SampleObject();
            
            // Act
            var result = redisCacheManager.TrySet(input, entity);
            
            // Assert
            result.Should().BeFalse();
        }
        
        [Fact]
        public async Task SetAsync_ShouldCallRedisDistributedCacheWithDefaultCacheOptions_WhenCalledWithoutCacheOptions()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            var entity = new SampleObject();
            
            // Act
            await redisCacheManager.SetAsync("key", entity);
            
            // Assert
            await redisDistributedCache
                .Received(1)
                .SetAsync("key", Arg.Any<byte[]>(), Arg.Any<DistributedCacheEntryOptions>(), Arg.Any<CancellationToken>());
        }
        
        [Fact]
        public async Task SetAsync_ShouldCallRedisDistributedCacheWithCustomCacheOptions_WhenCalledWithCacheOptions()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            var entity = new SampleObject();
            var cacheOptions = new DistributedCacheEntryOptions
            {
                SlidingExpiration = TimeSpan.FromDays(1)
            };
            
            // Act
            await redisCacheManager.SetAsync("key", entity, cacheOptions);
            
            // Assert
            await redisDistributedCache
                .Received(1)
                .SetAsync("key", Arg.Any<byte[]>(), cacheOptions, Arg.Any<CancellationToken>());
        }
        
        [Fact]
        public async Task SetAsync_ShouldThrowArgumentNullException_WhenKeyIsNull()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            var entity = new SampleObject();
            
            // Act
            Func<Task> act = async () => await redisCacheManager.SetAsync(null, entity);
            
            // Assert
            await act.Should().ThrowAsync<ArgumentNullException>().WithParameterName("key");
        }
        
                
        [Fact]
        public async Task SetAsync_ShouldThrowArgumentException_WhenKeyIsEmpty()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            var entity = new SampleObject();
            
            // Act
            Func<Task> act = async () => await redisCacheManager.SetAsync("", entity);

            
            // Assert
            await act.Should().ThrowAsync<ArgumentException>().WithParameterName("key");
        }

        [Fact]
        public void Refresh_ShouldCallDistributedCacheRefresh_WhenCalled()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            
            // Act
            redisCacheManager.Refresh("key");
            
            // Assert
            redisDistributedCache
                .Received(1)
                .Refresh("key");
        }
        
        [Fact]
        public void Refresh_ShouldThrowArgumentNullException_WhenKeyIsNull()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            
            // Act
            Action act = () => redisCacheManager.Refresh(null);
            
            // Assert
            act.Should().Throw<ArgumentNullException>().WithParameterName("key");
        }
        
                
        [Fact]
        public void Refresh_ShouldThrowArgumentException_WhenKeyIsEmpty()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            
            // Act
            Action act = () => redisCacheManager.Refresh(string.Empty);
            
            // Assert
            act.Should().Throw<ArgumentException>().WithParameterName("key");
        }
        
        [Fact]
        public void TryRefresh_ShouldCallRedisDistributedCacheAndReturnTrue_WhenCalledWithAKey()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            
            // Act
            var result = redisCacheManager.TryRefresh("key");
            
            // Assert
            redisDistributedCache
                .Received(1)
                .Refresh("key");
            result.Should().BeTrue();
        }
        
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void TryRefresh_ShouldReturnFalse_WhenKeyIsNullOrEmpty(string? input)
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            
            // Act
            var result = redisCacheManager.TryRefresh(input);
            
            // Assert
            result.Should().BeFalse();
        }
        
        [Fact]
        public async Task RefreshAsync_ShouldCallDistributedCacheRefresh_WhenCalled()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            
            // Act
            await redisCacheManager.RefreshAsync("key");
            
            // Assert
            await redisDistributedCache
                .Received(1)
                .RefreshAsync("key", Arg.Any<CancellationToken>());
        }
        
        [Fact]
        public async Task RefreshAsync_ShouldThrowArgumentNullException_WhenKeyIsNull()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            
            // Act
            Func<Task> act = async () => await redisCacheManager.RefreshAsync(null);
            
            // Assert
            await act.Should().ThrowAsync<ArgumentNullException>().WithParameterName("key");
        }
        
                
        [Fact]
        public async Task RefreshAsync_ShouldThrowArgumentException_WhenKeyIsEmpty()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            
            // Act
            Func<Task> act = async () => await redisCacheManager.RefreshAsync(string.Empty);

            
            // Assert
            await act.Should().ThrowAsync<ArgumentException>().WithParameterName("key");
        }
        
        [Fact]
        public void Remove_ShouldCallDistributedCacheRemove_WhenCalled()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            
            // Act
            redisCacheManager.Remove("key");
            
            // Assert
            redisDistributedCache
                .Received(1)
                .Remove("key");
        }
        
        [Fact]
        public void Remove_ShouldThrowArgumentNullException_WhenKeyIsNull()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            
            // Act
            Action act = () => redisCacheManager.Remove(null);
            
            // Assert
            act.Should().Throw<ArgumentNullException>().WithParameterName("key");
        }
        
                
        [Fact]
        public void Remove_ShouldThrowArgumentException_WhenKeyIsEmpty()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            
            // Act
            Action act = () => redisCacheManager.Remove(string.Empty);
            
            // Assert
            act.Should().Throw<ArgumentException>().WithParameterName("key");
        }
        
        [Fact]
        public void TryRemove_ShouldCallRedisDistributedCacheAndReturnTrue_WhenCalledWithAKey()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            
            // Act
            var result = redisCacheManager.TryRemove("key");
            
            // Assert
            redisDistributedCache
                .Received(1)
                .Remove("key");
            result.Should().BeTrue();
        }
        
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void TryRemove_ShouldReturnFalse_WhenKeyIsNullOrEmpty(string? input)
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            
            // Act
            var result = redisCacheManager.TryRemove(input);
            
            // Assert
            result.Should().BeFalse();
        }
        
        [Fact]
        public async Task RemoveAsync_ShouldCallDistributedCacheRemove_WhenCalled()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            
            // Act
            await redisCacheManager.RemoveAsync("key");
            
            // Assert
            await redisDistributedCache
                .Received(1)
                .RemoveAsync("key", Arg.Any<CancellationToken>());
        }
        
                
        [Fact]
        public async Task RemoveAsync_ShouldThrowArgumentNullException_WhenKeyIsNull()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            
            // Act
            Func<Task> act = async () => await redisCacheManager.RemoveAsync(null);
            
            // Assert
            await act.Should().ThrowAsync<ArgumentNullException>().WithParameterName("key");
        }
        
                
        [Fact]
        public async Task RemoveAsync_ShouldThrowArgumentException_WhenKeyIsEmpty()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);

            // Act
            Func<Task> act = async () => await redisCacheManager.RemoveAsync(string.Empty);

            
            // Assert
            await act.Should().ThrowAsync<ArgumentException>().WithParameterName("key");
        }

        [Fact]
        public void TryGet_ShouldReturnFalse_WhenPayloadCannotBeDeserialized()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            redisDistributedCache.Get("key").Returns(new byte[] { 1, 2, 3 });

            // Act
            var result = redisCacheManager.TryGet("key", out var response);

            // Assert
            result.Should().BeFalse();
            response.Should().BeNull();
        }

        [Fact]
        public async Task GetAsync_ShouldReturnNull_WhenPayloadCannotBeDeserialized()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            redisDistributedCache.GetAsync("key").Returns(new byte[] { 1, 2, 3 });

            // Act
            var result = await redisCacheManager.GetAsync("key");

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public async Task GetOrSetAsync_ShouldReturnCachedValueWithoutCallingFactory_WhenKeyExists()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            var cached = new SampleObject { SomeProp = 10 };
            redisDistributedCache.GetAsync("key", Arg.Any<CancellationToken>())
                .Returns(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(cached)));
            var factoryCalled = false;

            // Act
            var result = await redisCacheManager.GetOrSetAsync("key", _ =>
            {
                factoryCalled = true;
                return Task.FromResult<SampleObject?>(new SampleObject { SomeProp = 99 });
            });

            // Assert
            result.Should().BeEquivalentTo(cached);
            factoryCalled.Should().BeFalse();
            await redisDistributedCache.DidNotReceiveWithAnyArgs()
                .SetAsync(default!, default!, default!, default);
        }

        [Fact]
        public async Task GetOrSetAsync_ShouldCallFactoryStoreAndReturnValue_WhenKeyIsMissing()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            redisDistributedCache.GetAsync("key", Arg.Any<CancellationToken>()).Returns((byte[]?)null);
            var created = new SampleObject { SomeProp = 5 };

            // Act
            var result = await redisCacheManager.GetOrSetAsync("key", _ => Task.FromResult<SampleObject?>(created));

            // Assert
            result.Should().BeSameAs(created);
            await redisDistributedCache.Received(1)
                .SetAsync("key", Arg.Any<byte[]>(), Arg.Any<DistributedCacheEntryOptions>(), Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task GetOrSetAsync_ShouldUseGivenOptions_WhenKeyIsMissingAndOptionsProvided()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            redisDistributedCache.GetAsync("key", Arg.Any<CancellationToken>()).Returns((byte[]?)null);
            redisDistributedCache.CacheOptions.Returns(new DistributedCacheEntryOptions());
            var options = new DistributedCacheEntryOptions { SlidingExpiration = TimeSpan.FromMinutes(1) };

            // Act
            await redisCacheManager.GetOrSetAsync("key",
                _ => Task.FromResult<SampleObject?>(new SampleObject { SomeProp = 1 }), options);

            // Assert
            await redisDistributedCache.Received(1)
                .SetAsync("key", Arg.Any<byte[]>(), options, Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task GetOrSetAsync_ShouldUseDefaultOptions_WhenKeyIsMissingAndNoOptionsProvided()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            redisDistributedCache.GetAsync("key", Arg.Any<CancellationToken>()).Returns((byte[]?)null);
            var defaultOptions = new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1) };
            redisDistributedCache.CacheOptions.Returns(defaultOptions);

            // Act
            await redisCacheManager.GetOrSetAsync("key",
                _ => Task.FromResult<SampleObject?>(new SampleObject { SomeProp = 1 }));

            // Assert
            await redisDistributedCache.Received(1)
                .SetAsync("key", Arg.Any<byte[]>(), defaultOptions, Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task GetOrSetAsync_ShouldTreatCorruptPayloadAsMiss()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            redisDistributedCache.GetAsync("key", Arg.Any<CancellationToken>())
                .Returns(Encoding.UTF8.GetBytes("not-json"));
            var created = new SampleObject { SomeProp = 7 };

            // Act
            var result = await redisCacheManager.GetOrSetAsync("key", _ => Task.FromResult<SampleObject?>(created));

            // Assert
            result.Should().BeSameAs(created);
            await redisDistributedCache.Received(1)
                .SetAsync("key", Arg.Any<byte[]>(), Arg.Any<DistributedCacheEntryOptions>(), Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task GetOrSetAsync_ShouldNotStoreAndReturnNull_WhenFactoryReturnsNull()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            redisDistributedCache.GetAsync("key", Arg.Any<CancellationToken>()).Returns((byte[]?)null);

            // Act
            var result = await redisCacheManager.GetOrSetAsync("key", _ => Task.FromResult<SampleObject?>(null));

            // Assert
            result.Should().BeNull();
            await redisDistributedCache.DidNotReceiveWithAnyArgs()
                .SetAsync(default!, default!, default!, default);
        }

        [Fact]
        public async Task GetOrSetAsync_ShouldThrowArgumentNullException_WhenKeyIsNull()
        {
            var redisCacheManager = new RedisCacheManager<SampleObject>(Substitute.For<IRedisDistributedCache>());

            var act = () => redisCacheManager.GetOrSetAsync(null, _ => Task.FromResult<SampleObject?>(null));

            await act.Should().ThrowAsync<ArgumentNullException>();
        }

        [Fact]
        public async Task GetOrSetAsync_ShouldThrowArgumentException_WhenKeyIsEmpty()
        {
            var redisCacheManager = new RedisCacheManager<SampleObject>(Substitute.For<IRedisDistributedCache>());

            var act = () => redisCacheManager.GetOrSetAsync(string.Empty, _ => Task.FromResult<SampleObject?>(null));

            await act.Should().ThrowAsync<ArgumentException>();
        }

        [Fact]
        public async Task GetOrSetAsync_ShouldThrowArgumentNullException_WhenFactoryIsNull()
        {
            var redisCacheManager = new RedisCacheManager<SampleObject>(Substitute.For<IRedisDistributedCache>());

            var act = () => redisCacheManager.GetOrSetAsync<SampleObject?>("key", null);

            await act.Should().ThrowAsync<ArgumentNullException>().WithParameterName("factory");
        }

        [Fact]
        public async Task GetOrSetAsync_ShouldThrowArgumentException_WhenKeyIsWhiteSpace()
        {
            var redisCacheManager = new RedisCacheManager<SampleObject>(Substitute.For<IRedisDistributedCache>());

            var act = () => redisCacheManager.GetOrSetAsync("   ", _ => Task.FromResult<SampleObject?>(null));

            await act.Should().ThrowAsync<ArgumentException>();
        }

        [Fact]
        public async Task GetOrSetAsync_ShouldPassCancellationTokenToFactory_WhenKeyIsMissing()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            redisDistributedCache.GetAsync("key", Arg.Any<CancellationToken>()).Returns((byte[]?)null);
            using var cts = new CancellationTokenSource();
            CancellationToken receivedToken = default;

            // Act
            await redisCacheManager.GetOrSetAsync("key", ct =>
            {
                receivedToken = ct;
                return Task.FromResult<SampleObject?>(new SampleObject { SomeProp = 1 });
            }, cancellationToken: cts.Token);

            // Assert
            receivedToken.Should().Be(cts.Token);
        }

        // A typical loader returns Task<T> (non-nullable). These tests use it the way callers do;
        // they must compile without CS8619 and give back a non-nullable T.
        private static Task<SampleObject> LoadSampleAsync(CancellationToken _)
            => Task.FromResult(new SampleObject { SomeProp = 42 });

        [Fact]
        public async Task GetOrSetAsync_ShouldAcceptNonNullableLoaderMethodGroup_AndStoreResult()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            redisDistributedCache.GetAsync("key", Arg.Any<CancellationToken>()).Returns((byte[]?)null);

            // Act
            SampleObject result = await redisCacheManager.GetOrSetAsync("key", LoadSampleAsync);

            // Assert
            result.SomeProp.Should().Be(42);
            await redisDistributedCache.Received(1)
                .SetAsync("key", Arg.Any<byte[]>(), Arg.Any<DistributedCacheEntryOptions>(), Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task GetOrSetAsync_ShouldReturnCachedValue_WhenUsingNonNullableLoaderLambda()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            var cached = new SampleObject { SomeProp = 10 };
            redisDistributedCache.GetAsync("key", Arg.Any<CancellationToken>())
                .Returns(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(cached)));

            // Act
            SampleObject result = await redisCacheManager.GetOrSetAsync("key", ct => LoadSampleAsync(ct));

            // Assert
            result.Should().BeEquivalentTo(cached);
        }

        [Fact]
        public async Task GetOrSetAsync_ShouldReturnCachedSubclass_WhenBaseClassIsMarkedWithJsonDerivedType()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<MarkedAnimal>(redisDistributedCache);
            MarkedAnimal cached = new MarkedDog { Name = "Rex", Breed = "Husky" };
            redisDistributedCache.GetAsync("key", Arg.Any<CancellationToken>())
                .Returns(JsonSerializer.SerializeToUtf8Bytes(cached));
            var factoryCalled = false;

            // Act
            MarkedDog result = await redisCacheManager.GetOrSetAsync("key", _ =>
            {
                factoryCalled = true;
                return Task.FromResult(new MarkedDog { Name = "Other", Breed = "Other" });
            });

            // Assert
            result.Name.Should().Be("Rex");
            result.Breed.Should().Be("Husky");
            factoryCalled.Should().BeFalse();
        }

        [Fact]
        public async Task GetOrSetAsync_ShouldThrowOnFirstCall_WhenSubclassCannotRoundTrip()
        {
            // Arrange: PlainAnimal has no [JsonDerivedType], so a PlainDog would be stored as a PlainAnimal.
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<PlainAnimal>(redisDistributedCache);
            var factoryCalled = false;

            // Act
            var act = () => redisCacheManager.GetOrSetAsync("key", _ =>
            {
                factoryCalled = true;
                return Task.FromResult(new PlainDog());
            });

            // Assert
            await act.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage("*can't cache PlainDog*");
            factoryCalled.Should().BeFalse();
            await redisDistributedCache.DidNotReceiveWithAnyArgs().GetAsync(default!, default);
            await redisDistributedCache.DidNotReceiveWithAnyArgs()
                .SetAsync(default!, default!, default!, default);
        }

        [Fact]
        public async Task GetOrSetAsync_ShouldRoundTripSubclassAcrossTwoCalls_WhenBaseClassIsMarkedWithJsonDerivedType()
        {
            // Arrange: a substitute that behaves like a real cache (what is set is returned by the next get).
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            byte[]? stored = null;
            redisDistributedCache
                .When(c => c.SetAsync("key", Arg.Any<byte[]>(), Arg.Any<DistributedCacheEntryOptions>(), Arg.Any<CancellationToken>()))
                .Do(call => stored = call.ArgAt<byte[]>(1));
            redisDistributedCache.GetAsync("key", Arg.Any<CancellationToken>()).Returns(_ => stored);
            var redisCacheManager = new RedisCacheManager<MarkedAnimal>(redisDistributedCache);
            var factoryCalls = 0;
            Task<MarkedDog> Factory(CancellationToken _)
            {
                factoryCalls++;
                return Task.FromResult(new MarkedDog { Name = "Rex", Breed = "Husky" });
            }

            // Act
            MarkedDog first = await redisCacheManager.GetOrSetAsync("key", Factory);
            MarkedDog second = await redisCacheManager.GetOrSetAsync("key", Factory);

            // Assert
            first.Breed.Should().Be("Husky");
            second.Breed.Should().Be("Husky");
            factoryCalls.Should().Be(1);
        }

        [Fact]
        public async Task GetOrSetAsync_ShouldRoundTripSubclass_WhenCacheHasItsOwnSerializerOptions()
        {
            // Arrange: custom options that haven't been used yet, plus a set→get substitute.
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            redisDistributedCache.SerializerOptions.Returns(new JsonSerializerOptions(JsonSerializerDefaults.Web));
            byte[]? stored = null;
            redisDistributedCache
                .When(c => c.SetAsync("key", Arg.Any<byte[]>(), Arg.Any<DistributedCacheEntryOptions>(), Arg.Any<CancellationToken>()))
                .Do(call => stored = call.ArgAt<byte[]>(1));
            redisDistributedCache.GetAsync("key", Arg.Any<CancellationToken>()).Returns(_ => stored);
            var redisCacheManager = new RedisCacheManager<MarkedAnimal>(redisDistributedCache);
            var factoryCalls = 0;
            Task<MarkedDog> Factory(CancellationToken _)
            {
                factoryCalls++;
                return Task.FromResult(new MarkedDog { Name = "Rex", Breed = "Husky" });
            }

            // Act
            MarkedDog first = await redisCacheManager.GetOrSetAsync("key", Factory);
            MarkedDog second = await redisCacheManager.GetOrSetAsync("key", Factory);

            // Assert
            first.Breed.Should().Be("Husky");
            second.Breed.Should().Be("Husky");
            factoryCalls.Should().Be(1);
        }

        [Fact]
        public async Task GetOrSetAsync_ShouldThrowInvalidOperationException_WhenKeyHoldsADifferentSubclass()
        {
            // Arrange: the key holds a MarkedCat, but the caller asks for a MarkedDog.
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<MarkedAnimal>(redisDistributedCache);
            MarkedAnimal cached = new MarkedCat { Name = "Tom", Indoor = true };
            redisDistributedCache.GetAsync("key", Arg.Any<CancellationToken>())
                .Returns(JsonSerializer.SerializeToUtf8Bytes(cached));
            var factoryCalled = false;

            // Act
            var act = () => redisCacheManager.GetOrSetAsync("key", _ =>
            {
                factoryCalled = true;
                return Task.FromResult(new MarkedDog());
            });

            // Assert
            await act.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage("*MarkedCat, not MarkedDog*");
            factoryCalled.Should().BeFalse();
        }

        [Fact]
        public async Task TryRemoveAsync_ShouldReturnTrueAndRemove_WhenKeyIsValid()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            using var cts = new CancellationTokenSource();

            // Act
            var result = await redisCacheManager.TryRemoveAsync("key", cts.Token);

            // Assert
            result.Should().BeTrue();
            await redisDistributedCache.Received(1).RemoveAsync("key", cts.Token);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task TryRemoveAsync_ShouldReturnFalseWithoutCallingCache_WhenKeyIsInvalid(string? key)
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);

            // Act
            var result = await redisCacheManager.TryRemoveAsync(key);

            // Assert
            result.Should().BeFalse();
            await redisDistributedCache.DidNotReceiveWithAnyArgs().RemoveAsync(default!, default);
        }

        [Fact]
        public async Task TryRefreshAsync_ShouldReturnTrueAndRefresh_WhenKeyIsValid()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            using var cts = new CancellationTokenSource();

            // Act
            var result = await redisCacheManager.TryRefreshAsync("key", cts.Token);

            // Assert
            result.Should().BeTrue();
            await redisDistributedCache.Received(1).RefreshAsync("key", cts.Token);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task TryRefreshAsync_ShouldReturnFalseWithoutCallingCache_WhenKeyIsInvalid(string? key)
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);

            // Act
            var result = await redisCacheManager.TryRefreshAsync(key);

            // Assert
            result.Should().BeFalse();
            await redisDistributedCache.DidNotReceiveWithAnyArgs().RefreshAsync(default!, default);
        }

        [Theory]
        [InlineData("Set")]
        [InlineData("SetWithOptions")]
        [InlineData("SetAsync")]
        [InlineData("SetAsyncWithOptions")]
        [InlineData("Refresh")]
        [InlineData("RefreshAsync")]
        [InlineData("Remove")]
        [InlineData("RemoveAsync")]
        [InlineData("GetOrSetAsync")]
        public async Task ThrowingMethods_ShouldThrowWithoutCallingCache_WhenKeyIsWhiteSpace(string method)
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);
            var entity = new SampleObject();
            var options = new DistributedCacheEntryOptions();
            const string key = "   ";

            // Act
            Func<Task> act = async () =>
            {
                switch (method)
                {
                    case "Set": redisCacheManager.Set(key, entity); break;
                    case "SetWithOptions": redisCacheManager.Set(key, entity, options); break;
                    case "SetAsync": await redisCacheManager.SetAsync(key, entity); break;
                    case "SetAsyncWithOptions": await redisCacheManager.SetAsync(key, entity, options); break;
                    case "Refresh": redisCacheManager.Refresh(key); break;
                    case "RefreshAsync": await redisCacheManager.RefreshAsync(key); break;
                    case "Remove": redisCacheManager.Remove(key); break;
                    case "RemoveAsync": await redisCacheManager.RemoveAsync(key); break;
                    case "GetOrSetAsync": await redisCacheManager.GetOrSetAsync(key, _ => Task.FromResult(entity)); break;
                }
            };

            // Assert
            await act.Should().ThrowExactlyAsync<ArgumentException>()
                .WithParameterName("key")
                .WithMessage("Required input key was empty.*");
            redisDistributedCache.ReceivedCalls().Should().BeEmpty();
        }

        [Fact]
        public async Task SetAsync_WithOptions_ShouldThrowArgumentNullException_WhenKeyIsNull()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<SampleObject>(redisDistributedCache);

            // Act
            var act = () => redisCacheManager.SetAsync(null, new SampleObject(), new DistributedCacheEntryOptions());

            // Assert
            await act.Should().ThrowExactlyAsync<ArgumentNullException>().WithParameterName("key");
            redisDistributedCache.ReceivedCalls().Should().BeEmpty();
        }

        [Fact]
        public void Set_ShouldStoreOnlyBaseFields_WhenSubclassCheckIsOff()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<PlainAnimal>(redisDistributedCache);

            // Act
            redisCacheManager.Set("key", new PlainDog { Name = "Rex", Breed = "Husky" });

            // Assert
            redisDistributedCache.Received(1).Set("key",
                Arg.Is<byte[]>(b => Encoding.UTF8.GetString(b) == "{\"Name\":\"Rex\"}"),
                Arg.Any<DistributedCacheEntryOptions>());
        }

        [Theory]
        [InlineData("Set")]
        [InlineData("SetWithOptions")]
        [InlineData("TrySet")]
        [InlineData("TrySetWithOptions")]
        [InlineData("SetAsync")]
        [InlineData("SetAsyncWithOptions")]
        [InlineData("GetOrSetAsync")]
        public async Task Write_ShouldThrowAndStoreNothing_WhenSubclassDataWouldBeLost(string method)
        {
            // Arrange
            var redisDistributedCache = StrictCache();
            var redisCacheManager = new RedisCacheManager<PlainAnimal>(redisDistributedCache);
            PlainAnimal dog = new PlainDog { Name = "Rex", Breed = "Husky" };
            var options = new DistributedCacheEntryOptions();

            // Act
            Func<Task> act = async () =>
            {
                switch (method)
                {
                    case "Set": redisCacheManager.Set("key", dog); break;
                    case "SetWithOptions": redisCacheManager.Set("key", dog, options); break;
                    case "TrySet": redisCacheManager.TrySet("key", dog); break;
                    case "TrySetWithOptions": redisCacheManager.TrySet("key", dog, options); break;
                    case "SetAsync": await redisCacheManager.SetAsync("key", dog); break;
                    case "SetAsyncWithOptions": await redisCacheManager.SetAsync("key", dog, options); break;
                    case "GetOrSetAsync": await redisCacheManager.GetOrSetAsync("key", _ => Task.FromResult(dog)); break;
                }
            };

            // Assert
            await act.Should().ThrowExactlyAsync<InvalidOperationException>()
                .WithMessage("*[JsonDerivedType(typeof(PlainDog), \"plaindog\")]*");
            redisDistributedCache.ReceivedCalls()
                .Should().NotContain(call => call.GetMethodInfo().Name.StartsWith("Set"));
        }

        [Fact]
        public void Set_ShouldThrow_WhenSubclassIsListedWithoutAName()
        {
            // Arrange
            var redisCacheManager = new RedisCacheManager<NamelessAnimal>(StrictCache());

            // Act
            var act = () => redisCacheManager.Set("key", new NamelessDog());

            // Assert
            act.Should().ThrowExactly<InvalidOperationException>().WithMessage("*add or replace*");
        }

        [Fact]
        public void Set_ShouldStore_WhenStrictAndNoDataWouldBeLost()
        {
            // Arrange
            var redisDistributedCache = StrictCache();

            // Act
            new RedisCacheManager<PlainAnimal>(redisDistributedCache).Set("exact", new PlainAnimal());
            new RedisCacheManager<PlainAnimal>(redisDistributedCache).Set("proxy", Substitute.ForPartsOf<PlainAnimal>());
            new RedisCacheManager<MarkedAnimal>(redisDistributedCache).Set("named", new MarkedDog());
            new RedisCacheManager<IEnumerable<PlainAnimal>>(redisDistributedCache).Set("list", new List<PlainAnimal>());
            new RedisCacheManager<PlainAnimal>(redisDistributedCache).Set("null", null);

            // Assert
            redisDistributedCache.ReceivedCalls()
                .Count(call => call.GetMethodInfo().Name == "Set").Should().Be(5);
        }

        [Fact]
        public async Task GetOrSetAsync_ShouldThrowOnTheFirstCall_WhenSubclassIsListedWithoutAName()
        {
            // Arrange
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            var redisCacheManager = new RedisCacheManager<NamelessAnimal>(redisDistributedCache);

            // Act
            var act = () => redisCacheManager.GetOrSetAsync("key", _ => Task.FromResult(new NamelessDog()));

            // Assert
            await act.Should().ThrowExactlyAsync<InvalidOperationException>();
            redisDistributedCache.ReceivedCalls()
                .Should().NotContain(call => call.GetMethodInfo().Name.EndsWith("Async"));
        }

        [Fact]
        public void Set_ShouldReadBackAsTheSubclass_WhenSubclassHasAName()
        {
            // Arrange
            var redisCacheManager = new RedisCacheManager<MarkedAnimal>(new FakeRedisDistributedCache());

            // Act
            redisCacheManager.Set("key", new MarkedDog { Name = "Rex", Breed = "Husky" });
            redisCacheManager.TryGet("key", out var result);

            // Assert
            result.Should().BeOfType<MarkedDog>().Which.Breed.Should().Be("Husky");
        }

        [Fact]
        public async Task GetOrSetAsync_ShouldStoreTheNamedSubclass_WhenStrict()
        {
            // Arrange
            var redisDistributedCache = StrictCache();
            var redisCacheManager = new RedisCacheManager<MarkedAnimal>(redisDistributedCache);
            MarkedAnimal dog = new MarkedDog { Breed = "Husky" };

            // Act
            await redisCacheManager.GetOrSetAsync("key", _ => Task.FromResult(dog));

            // Assert
            await redisDistributedCache.Received(1).SetAsync("key",
                Arg.Is<byte[]>(b => Encoding.UTF8.GetString(b).StartsWith("{\"$type\":\"dog\"")),
                Arg.Any<DistributedCacheEntryOptions>(), Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task GetOrSetAsync_ShouldStoreOnlyBaseFields_WhenSubclassCheckIsOff()
        {
            // Arrange
            var redisCacheManager = new RedisCacheManager<PlainAnimal>(new FakeRedisDistributedCache());
            PlainAnimal dog = new PlainDog { Name = "Rex", Breed = "Husky" };

            // Act
            await redisCacheManager.GetOrSetAsync("key", _ => Task.FromResult(dog));
            var cached = await redisCacheManager.GetAsync("key");

            // Assert
            cached.Should().BeOfType<PlainAnimal>().Which.Name.Should().Be("Rex");
        }

        [Fact]
        public void Set_ShouldThrow_WhenStrictAndTheValueWouldLoseData()
        {
            // Arrange
            var cache = StrictCache();

            // Act
            Action interfaceManager = () => new RedisCacheManager<IPet>(cache).Set("key", new PetFish());
            Action abstractManager = () => new RedisCacheManager<Shape>(cache).Set("key", new Circle());
            Action subclassProxy = () =>
                new RedisCacheManager<PlainAnimal>(cache).Set("key", Substitute.ForPartsOf<PlainDog>());
            Action unlistedSubclass = () =>
                new RedisCacheManager<MarkedAnimal>(cache).Set("key", new UnlistedFish());

            // Assert
            interfaceManager.Should().ThrowExactly<InvalidOperationException>();
            abstractManager.Should().ThrowExactly<InvalidOperationException>();
            subclassProxy.Should().ThrowExactly<InvalidOperationException>();
            unlistedSubclass.Should().ThrowExactly<InvalidOperationException>();
        }

        [Fact]
        public void Set_ShouldThrowAndStoreNothing_WhenProxyOfListedSubclassWouldFallBackToTheBase()
        {
            // Arrange
            var cache = StrictCache();
            var redisCacheManager = new RedisCacheManager<BaseFallbackAnimal>(cache);

            // Act
            var act = () => redisCacheManager.Set("key", Substitute.ForPartsOf<BaseFallbackDog>());

            // Assert
            act.Should().ThrowExactly<InvalidOperationException>().WithMessage("*FallBackToNearestAncestor*");
            cache.ReceivedCalls().Should().NotContain(call => call.GetMethodInfo().Name.StartsWith("Set"));
        }

        [Fact]
        public void Set_ShouldStore_WhenStrictAndTheFallbackLosesNothing()
        {
            // Arrange
            var cache = StrictCache();
            var nearestAncestor = Substitute.ForPartsOf<AncestorFallbackDog>();
            nearestAncestor.Breed = "Husky";

            // Act
            new RedisCacheManager<BaseFallbackAnimal>(cache).Set("plain", new BaseFallbackDog());
            new RedisCacheManager<BaseFallbackAnimal>(cache).Set("baseProxy", Substitute.ForPartsOf<BaseFallbackAnimal>());
            new RedisCacheManager<AncestorFallbackAnimal>(cache).Set("ancestor", nearestAncestor);

            // Assert
            cache.ReceivedCalls().Count(call => call.GetMethodInfo().Name == "Set").Should().Be(3);
            cache.Received(1).Set("ancestor",
                Arg.Is<byte[]>(b => Encoding.UTF8.GetString(b) == "{\"$type\":\"dog\",\"Breed\":\"Husky\"}"),
                Arg.Any<DistributedCacheEntryOptions>());
        }

        [Fact]
        public void Set_ShouldStore_WhenStrictAndTheValueIsNotWrittenMemberByMember()
        {
            // Arrange
            var cache = StrictCache();
            cache.SerializerOptions.Returns(new JsonSerializerOptions { Converters = { new PlainAnimalConverter() } });

            // Act
            new RedisCacheManager<object>(cache).Set("object", new PlainDog());
            new RedisCacheManager<IReadOnlyDictionary<string, int>>(cache).Set("map", new Dictionary<string, int>());
            new RedisCacheManager<PlainAnimal>(cache).Set("converter", new PlainDog());

            // Assert
            cache.ReceivedCalls().Count(call => call.GetMethodInfo().Name == "Set").Should().Be(3);
        }

        [Fact]
        public void TrySet_ShouldReturnFalseWithoutThrowing_WhenStrictAndTheKeyIsBlank()
        {
            // Arrange
            var redisCacheManager = new RedisCacheManager<PlainAnimal>(StrictCache());

            // Act
            var result = redisCacheManager.TrySet(" ", new PlainDog());

            // Assert
            result.Should().BeFalse();
        }

        [Fact]
        public void ThrowOnSubclassDataLoss_ShouldBeOff_ForAnImplementationThatDoesNotDefineIt()
        {
            // Arrange
            IRedisDistributedCache cache = new FakeRedisDistributedCache();

            // Assert
            cache.ThrowOnSubclassDataLoss.Should().BeFalse();
        }

        [Fact]
        public void Set_ShouldStoreWithoutChecking_WhenStrictAndOnlyNestedOrCollectionDataIsLost()
        {
            // Arrange
            var cache = new FakeRedisDistributedCache();
            var strict = StrictCache();
            strict.When(c => c.Set(Arg.Any<string>(), Arg.Any<byte[]>(), Arg.Any<DistributedCacheEntryOptions>()))
                .Do(call => cache.Set(call.Arg<string>(), call.Arg<byte[]>(), call.Arg<DistributedCacheEntryOptions>()));
            var dog = new PlainDog { Name = "Rex", Breed = "Husky" };

            // Act
            new RedisCacheManager<Kennel>(strict).Set("property", new Kennel { Resident = dog });
            new RedisCacheManager<List<PlainAnimal>>(strict).Set("item", new List<PlainAnimal> { dog });
            new RedisCacheManager<List<PlainAnimal>>(strict).Set("paged", new PagedList<PlainAnimal> { TotalCount = 5 });

            // Assert
            Encoding.UTF8.GetString(cache.Get("property")!).Should().Be("{\"Resident\":{\"Name\":\"Rex\"}}");
            Encoding.UTF8.GetString(cache.Get("item")!).Should().Be("[{\"Name\":\"Rex\"}]");
            Encoding.UTF8.GetString(cache.Get("paged")!).Should().Be("[]");
        }

        [Fact]
        public void Set_ShouldFailInTheSerializer_WhenAListedBaseGetsAnUnlistedRuntimeType()
        {
            // Arrange
            var notStrict = Substitute.For<IRedisDistributedCache>();
            var strict = StrictCache();

            // Act
            Action unlistedSubclass = () =>
                new RedisCacheManager<MarkedAnimal>(notStrict).Set("key", new UnlistedFish());
            Action proxyOfListedSubclass = () =>
                new RedisCacheManager<MarkedAnimal>(strict).Set("key", Substitute.ForPartsOf<MarkedDog>());

            // Assert
            unlistedSubclass.Should().ThrowExactly<NotSupportedException>();
            proxyOfListedSubclass.Should().ThrowExactly<NotSupportedException>();
            notStrict.ReceivedCalls().Should().NotContain(call => call.GetMethodInfo().Name.StartsWith("Set"));
            strict.ReceivedCalls().Should().NotContain(call => call.GetMethodInfo().Name.StartsWith("Set"));
        }

        [Fact]
        public async Task Write_ShouldReportTheBlankKeyFirst_WhenStrictAndTheValueWouldLoseData()
        {
            // Arrange
            var redisCacheManager = new RedisCacheManager<PlainAnimal>(StrictCache());

            // Act
            Action set = () => redisCacheManager.Set(" ", new PlainDog());
            Func<Task> setAsync = () => redisCacheManager.SetAsync(" ", new PlainDog());

            // Assert
            set.Should().ThrowExactly<ArgumentException>().WithParameterName("key");
            await setAsync.Should().ThrowExactlyAsync<ArgumentException>().WithParameterName("key");
        }

        [Fact]
        public async Task GetOrSetAsync_ShouldStoreTheValue_WhenStrictAndTheFactoryReturnsTheManagersType()
        {
            // Arrange
            var redisDistributedCache = StrictCache();
            var redisCacheManager = new RedisCacheManager<PlainAnimal>(redisDistributedCache);

            // Act
            PlainAnimal result = await redisCacheManager.GetOrSetAsync("key",
                _ => Task.FromResult(new PlainAnimal { Name = "Rex" }));

            // Assert
            result.Name.Should().Be("Rex");
            await redisDistributedCache.Received(1).SetAsync("key",
                Arg.Is<byte[]>(b => Encoding.UTF8.GetString(b) == "{\"Name\":\"Rex\"}"),
                Arg.Any<DistributedCacheEntryOptions>(), Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task GetOrSetAsync_ShouldStoreNothing_WhenStrictAndTheFactoryReturnsNull()
        {
            // Arrange
            var redisDistributedCache = StrictCache();
            var redisCacheManager = new RedisCacheManager<PlainAnimal>(redisDistributedCache);

            // Act
            var result = await redisCacheManager.GetOrSetAsync("key", _ => Task.FromResult<PlainAnimal?>(null));

            // Assert
            result.Should().BeNull();
            redisDistributedCache.ReceivedCalls()
                .Should().NotContain(call => call.GetMethodInfo().Name.StartsWith("Set"));
        }

        private sealed class PlainAnimalConverter : JsonConverter<PlainAnimal>
        {
            public override PlainAnimal Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
                => throw new NotSupportedException();

            public override void Write(Utf8JsonWriter writer, PlainAnimal value, JsonSerializerOptions options)
                => writer.WriteStringValue(value.Name);
        }

        private static IRedisDistributedCache StrictCache()
        {
            var redisDistributedCache = Substitute.For<IRedisDistributedCache>();
            redisDistributedCache.ThrowOnSubclassDataLoss.Returns(true);
            return redisDistributedCache;
        }
    }
#pragma warning restore CS8625
#pragma warning restore CS8604
}