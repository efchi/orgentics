using Orgentics.Infra;

namespace Orgentics.Infra.Sync
{
    /// <summary>
    /// Pool of Workers that processes items from a Stream.
    /// This class uses blocking operations and should be used for CPU-bound tasks that generally do not benefit from the async/await model.
    /// </summary>
    public class Pool<T, C>(C context, Stream<T> stream, Work<T, C> work) where C : class
    {        
        public readonly C Context = context;
        internal readonly Stream<T> Stream = stream;
        internal readonly Work<T, C> Work = work;
        public readonly List<Worker<T, C>> Workers = [];

        /// <summary>
        /// Constructor for a Pool that operates independently on a private Stream.
        /// </summary>
        public Pool(C context, Work<T, C> work) : this(context, new(), work) 
        {
        }

        #region Ingestion

        public void Push(T item) =>
            Stream.Push(item);

        public void Push(IEnumerable<T> items) =>
            Stream.Push(items);

        #endregion

        #region State Control

        /// <summary>
        /// Spawns the specified number of Workers in the Pool.
        /// </summary>
        public void Spawn(int count, bool background = true) =>
            Ops.Times(count, () => Workers.Add(new(this, background)));

        /// <summary>
        /// Starts all Workers in the Pool.
        /// </summary>
        public void Start() =>
            Ops.Each(Workers, worker => worker.Start());       
            
        /// <summary>
        /// Pauses all Workers in the Pool.
        /// </summary>
        public void Pause() =>
            Ops.Each(Workers, worker => worker.Pause());

        /// <summary>
        /// Shutdown all Workers in the Pool. 
        /// </summary>
        public void Shutdown() =>
            Ops.Each(Workers, worker => worker.Shutdown());
        
        /// <summary>
        /// Shutdown all Workers in the Pool, waiting for all Workers to complete their current actions.
        /// </summary>
        public void Join() =>
            Ops.Each(Workers, worker => worker.Join());

        #endregion

        #region State Indicators

        public int StreamCount => Stream.Count;
        public int TotalWorkersCount => Workers.Count;
        public int StartedWorkersCount => Workers.Count(worker => worker.Started);
        public int PausedWorkersCount => Workers.Count(worker => worker.Paused);
        public int WaitingWorkersCount => Workers.Count(worker => worker.Waiting);
        public int WorkingWorkersCount => Workers.Count(worker => worker.Working);

        public int TakenItemsCount { get; private set; }
        public int ProcessedItemsCount { get; private set; }
        public TimeSpan AverageTakeTime { get; private set; }
        public TimeSpan MinimumTakeTime { get; private set; }
        public TimeSpan MaximumTakeTime { get; private set; }
        public TimeSpan MaximumProcessingTime { get; private set; }
        public TimeSpan AverageProcessingTime { get; private set; }
        public TimeSpan MinimumProcessingTime { get; private set; }

        // Averaging parameters for Exponential Moving Average (EMA):
        // Alpha -> 0: avg is closed to most recent value;
        // Alpha -> 1: avg is closer to initial value.
        const double ProcessedAlpha = 0.75;
        const double TakenAlpha = 0.75;

        #endregion

        #region Worker Signals

        /// <summary>
        /// Signals the Pool that a Worker has taken an item from the Stream. 
        /// Used to monitor the average queue wait time and other metrics.
        /// </summary>
        internal void SignalTaken(TimeSpan elapsed)
        {
            TakenItemsCount++;

            if (elapsed < MinimumTakeTime)
                MinimumTakeTime = elapsed;
            else if (elapsed > MaximumTakeTime)
                MaximumTakeTime = elapsed;

            // Exponential Moving Average
            AverageTakeTime += (elapsed - AverageTakeTime) * TakenAlpha;
        }

        /// <summary>
        /// Signals the Pool that a Worker has finished processing an item.
        /// This is used to monitor the average execution time and other metrics.
        /// </summary>
        internal void SignalProcessed(bool result, TimeSpan elapsed)
        {
            ProcessedItemsCount++;

            if (elapsed < MinimumProcessingTime)
                MinimumProcessingTime = elapsed;
            else if (elapsed > MaximumProcessingTime)
                MaximumProcessingTime = elapsed;

            // Exponential Moving Average
            AverageProcessingTime += (elapsed - AverageProcessingTime) * ProcessedAlpha;
        }

        /// <summary>
        /// Signals the Pool that a Worker has been Shutdown. 
        /// This should mark the Worker object and its children for garbage collection.
        /// </summary>
        internal void SignalShutdown(Worker<T, C> worker) =>
            Workers.Remove(worker);

        #endregion
    }
}
