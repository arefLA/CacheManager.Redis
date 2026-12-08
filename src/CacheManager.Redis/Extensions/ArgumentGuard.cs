using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace CacheManager.Redis.Extensions
{
    internal static class ArgumentGuard
    {
        public static void ThrowIfNullOrWhiteSpace([NotNull] string? value,
            [CallerArgumentExpression(nameof(value))] string? paramName = null)
        {
            ArgumentNullException.ThrowIfNull(value, paramName);

            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException($"Required input {paramName} was empty.", paramName);
        }
    }
}
