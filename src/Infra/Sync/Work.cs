using System.Diagnostics;

namespace Orgentics.Infra.Sync
{
    /// <summary>
    /// This delegate represents an unit of Work performed by a Worker.
    /// A Work function takes the Worker's internal Stopwatch as input (eg. to avoid creating a new one for each invocation)
    /// and should return a result indicating if the item was processed successfully (true) or not (false).
    /// </summary>
    public delegate bool Work<T, C>(T item, C context, Stopwatch stopwatch) where C : class;
}
