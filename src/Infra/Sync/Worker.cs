using System.Diagnostics;

namespace Orgentics.Infra.Sync
{
    /// <summary>
    /// Worker that processes incoming items from a Stream. 
    /// A Worker can belong to a Pool of workers or operate independently.
    /// </summary>
    public class Worker<T, C> where C : class
    {
        readonly Pool<T, C> Pool;
        readonly Stream<T> Stream;
        readonly Work<T, C> Work;
        readonly Stopwatch Stopwatch = new();
        
        readonly Thread Thread;
        readonly ManualResetEventSlim GoSignal;
        CancellationTokenSource CancellationTokenSource;
        CancellationToken CancellationToken;
        
        public readonly bool IsBackgroundThread;
        public int ThreadId => Thread.ManagedThreadId;

        /// <summary>
        /// Constructor for a Worker that operates on the provided Stream. 
        /// </summary>
        public Worker(Pool<T, C> pool, bool isBackground = true)
        {
            Pool = pool;
            Stream = pool.Stream;
            Work = pool.Work;
            IsBackgroundThread = isBackground;
            Thread = new Thread(() => ThreadLambda()) { IsBackground = isBackground };
            GoSignal = new(initialState: true);
            CancellationTokenSource = new CancellationTokenSource();
            CancellationToken = CancellationTokenSource.Token;
        }

        #region State Indicators

        /// <summary>
        /// Indicates whether the Worker thread has been started.
        /// </summary>
        public bool Started => !Thread.ThreadState.HasFlag(System.Threading.ThreadState.Unstarted);

        /// <summary>
        /// Indicates whether the Worker has been paused.
        /// </summary>
        public bool Paused => !GoSignal.IsSet;

        /// <summary>
        /// Indicates whether the Worker is waiting for an item, regardless of its paused state.
        /// </summary>
        public bool Waiting { get; private set; }

        /// <summary>
        /// Indicates whether the Worker is performing a Work, regardless of its paused state.
        /// </summary>
        public bool Working { get; private set; }

        #endregion

        #region State Control

        // Control variable for Pause (the CTS API doesn't support different Cancel reasons).
        bool WasCanceledByPauseWhileWaiting = false;

        /// <summary>
        /// Starts the Worker for the first time or resumes it from a paused state.
        /// </summary>
        public void Start()
        {
            if (!Started)
                Thread.Start();
            else
                GoSignal.Set();
        }

        /// <summary>
        /// Pauses the Worker, preventing it from executing its next iteration until resumed. The current execution won't be affected.
        /// If the Worker is waiting for an item, it will remain paused until resumed.
        /// </summary>
        public void Pause()
        {
            GoSignal.Reset();

            if (Waiting)
            {
                // If the Worker is waiting for an item, we cancel the current wait operation and continue the loop (see second try-catch).
                WasCanceledByPauseWhileWaiting = true;
                CancellationTokenSource.Cancel();
            }
        }

        /// <summary>
        /// Shutdown the Worker, stopping it from executing any further actions. The current execution won't be affected.
        /// If the Worker is paused or waiting for an item, it will shutdown immediately.
        /// If the Worker is not started yet, it will shutdown immediately after the thread start.
        /// </summary>
        public void Shutdown()
        {
            if (!CancellationTokenSource.IsCancellationRequested)
                CancellationTokenSource.Cancel();
        }

        /// <summary>
        /// Waits for the Worker thread to complete its current action. 
        /// Use it after Shutdown to ensure the Worker has finished processing its current item.
        /// </summary>
        public bool Join(int millisecondsTimeout = Timeout.Infinite) =>
            Thread.Join(millisecondsTimeout);

        #endregion

        #region Internal Worker Logic

        /// <summary>
        /// Entry point of the Worker thread.
        /// </summary>
        Action ThreadLambda => () =>
        {
            // Check for Shutdown.
            while (!CancellationToken.IsCancellationRequested)
            {
                Stopwatch.Reset();
                try
                {
                    // Wait while Paused.
                    GoSignal.Wait(CancellationToken);
                }
                catch (OperationCanceledException)
                {
                    // Worker was Shutdown while Paused: exit loop.
                    break;
                }

                // Wait for an item from the Stream.
                T item;
                try
                {
                    Stopwatch.Start();
                    Waiting = true;
                    item = Stream.Take(CancellationToken);
                    Waiting = false;
                    Stopwatch.Stop();
                }
                catch (OperationCanceledException)
                {
                    if (WasCanceledByPauseWhileWaiting)
                    {
                        // Worker was Paused while waiting: reset the flag and continue loop from wait point (first try-catch).
                        // When looping again, we need to reset change the CancellationTokenSource object to avoid reusing the same token (otherwise we will Shutdown).
                        WasCanceledByPauseWhileWaiting = false;
                        CancellationTokenSource = new CancellationTokenSource();
                        CancellationToken = CancellationTokenSource.Token;
                        continue;
                    }
                    else
                        // Worker was Shutdown while waiting: exit loop
                        break;
                }

                // The Pool can compute statistics about its workers (ie. average wait time).
                Pool?.SignalTaken(Stopwatch.Elapsed);

                // Execute the work unit.
                bool result = false;
                try
                {
                    Stopwatch.Restart();
                    Working = true;
                    result = Work(item, Pool?.Context, Stopwatch);
                    Working = false;
                    Stopwatch.Stop();
                }
                catch
                {
                    // Won't log anything here: logs must be handled by the action itself.
                    // Here the action result is false, indicating a failure.
                }

                // The Pool can compute statistics about its workers (ie. average process time).
                Pool?.SignalProcessed(result, Stopwatch.Elapsed);
            }

            // Shutdown: let the Pool know that the Worker has finished.
            Pool?.SignalShutdown(this);
        };

        #endregion
    }
}
