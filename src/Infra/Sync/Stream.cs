using Orgentics.Infra;
using System.Collections.Concurrent;

namespace Orgentics.Infra.Sync
{
    /// <summary>
    /// Stream is a thread-safe collection that allows for concurrent writing and reading of items,
    /// blocking the current thread until an item is available (ie. no need for polling).
    /// </summary>
    public class Stream<T>
    {
        readonly BlockingCollection<T> Queue;

        public Stream() =>
            Queue = new(new ConcurrentQueue<T>());

        public void Push(T item) =>
            Queue.Add(item);

        public void Push(IEnumerable<T> items) =>
            Ops.Each(items, Push);

        public int Count =>
            Queue.Count;

        /// <summary>
        /// Waits for a single item to be available and returns it.
        /// </summary>
        public T Take(CancellationToken? cancellationToken = default) => 
            cancellationToken is null ?
                Queue.Take() :
                Queue.Take(cancellationToken.Value);

        /// <summary>
        /// Waits for one or more items to be available and returns them. The number of returned items is limited to the specified maximum.
        /// </summary>
        public IEnumerable<T> TakeMany(int max = int.MaxValue, CancellationToken? cancellationToken = default)
        {
            var first = Take(cancellationToken);
            var items = new List<T> { first };

            for (var i = 1; i < max && Queue.TryTake(out T? message); i++)
                items.Add(message);

            return items;
        }
    }
}
