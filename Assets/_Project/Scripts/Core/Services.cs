using System;
using System.Collections.Generic;

namespace Lumi.Core
{
    /// <summary>Tiny service locator. Services are registered by the bootstrap and read by screens.</summary>
    public static class Services
    {
        static readonly Dictionary<Type, object> Map = new();

        public static void Register<T>(T service) where T : class => Map[typeof(T)] = service;

        public static T Get<T>() where T : class =>
            Map.TryGetValue(typeof(T), out var s) ? (T)s : throw new InvalidOperationException($"Service {typeof(T).Name} not registered. Start from the Boot scene or call GameBootstrap.EnsureBooted().");

        public static bool TryGet<T>(out T service) where T : class
        {
            if (Map.TryGetValue(typeof(T), out var s)) { service = (T)s; return true; }
            service = null; return false;
        }

        public static bool Has<T>() where T : class => Map.ContainsKey(typeof(T));

        public static void Clear() => Map.Clear();
    }
}
