using MrBilit.Repository.Abstractions;
using System.Collections.Concurrent;

namespace MrBilit.Repository.Caching.MemoryCache
{
    public class MemoryMapCacheProvider<T> : INonSynchronizedCacheProvider<T>, IMapCacheProvider<T> where T : class
    {
        private ConcurrentDictionary<string, T>? _cache;
        private Func<T, string> _keySelector;

        public MemoryMapCacheProvider(Func<T, string> keySelector)
        {
            _keySelector = keySelector ?? throw new ArgumentNullException(nameof(keySelector));
        }

        public ValueTask<T?> GetValueOrDefaultAsync(string key)
        {
            if (_cache == null)
            {
                throw new InvalidOperationException("Memory map cache is not intialized yet.");
            }
            return ValueTask.FromResult(_cache.GetValueOrDefault(key));
        }

        public T? GetValueOrDefault(string key)
        {
            var cache = Volatile.Read(ref _cache);

            if (_cache == null)
            {
                throw new InvalidOperationException("Memory map cache is not intialized yet.");
            }
            return _cache.GetValueOrDefault(key);
        }

        public async ValueTask ResyncAsync(IEnumerable<T> values)
        {
            await InitAsync(values);
        }

        public ValueTask InitAsync(IEnumerable<T> values)
        {
            var newCache = new ConcurrentDictionary<string, T>();

            foreach (var value in values)
            {
                var key = _keySelector(value);

                if (!string.IsNullOrEmpty(key))
                {
                    newCache.AddOrUpdate(key, value, (_, _) => value);
                }
            }

            Interlocked.Exchange(ref _cache, newCache);

            return ValueTask.CompletedTask;
        }

    }
}
