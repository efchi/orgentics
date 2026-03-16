using System.Collections.Concurrent;

namespace Orgentics.Core
{
    class MemoryItemModel
    {
        public string Key { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
    }

    /// <summary>
    /// This class is used to manage transient memory for agents.
    /// </summary>
    class Memory
    {
        #region Instance Management

        private Memory() 
        {
        }

        // A global Organization memory, shared by all workers in the same Organization.
        static ConcurrentDictionary<Guid, Memory> OrganizationInstances { get; } = new();

        // A memory instance for each Role, shared by all workers with the same Role in the same Organization.
        static ConcurrentDictionary<(Guid, string), Memory> RoleInstances { get; } = new();

        // A memory instance for each worker, not shared with any other worker.
        static ConcurrentDictionary<int, Memory> WorkerInstances { get; } = new();

        /// <summary>
        /// Gets or creates the Organization-level memory instance for the specified Organization. 
        /// </summary>
        internal static Memory OfOrganization(Guid organizationId) =>
            OrganizationInstances.GetOrAdd(organizationId, id => new Memory());

        /// <summary>
        /// Gets or creates the Role-level memory instance for the specified Organization and Role. 
        /// </summary>
        internal static Memory OfRole(Guid organizationId, string roleName) =>
            RoleInstances.GetOrAdd((organizationId, roleName), id => new Memory());

        /// <summary>
        /// Gets or creates the Worker-level memory instance for the specified worker thread. 
        /// </summary>
        internal static Memory OfWorker(int workerThreadId) =>
            WorkerInstances.GetOrAdd(workerThreadId, id => new Memory());

        #endregion

        #region Memory Operations

        // Memory entries stored in a thread-safe dictionary.
        readonly ConcurrentDictionary<string, string> Entries = new();

        /// <summary>
        /// Gets the value associated with the specified key, or null if the key does not exist. 
        /// </summary>
        public string? Get(string key) =>
            Entries.GetValueOrDefault(key);

        /// <summary>
        /// Sets the value for the specified key, adding a new entry if the key does not exist, or updating the existing entry if the key already exists. 
        /// </summary>
        public bool Set(string key, string value) =>
            Entries.AddOrUpdate(key, value, (k, old) => value) != null;

        /// <summary>
        /// Removes the value associated with the specified key, if it exists. 
        /// </summary>
        public bool Unset(string key) =>
            Entries.TryRemove(key, out _);

        /// <summary>
        /// Lists all key-value pairs where the key starts with the specified prefix. 
        /// If the prefix is null or empty, lists all key-value pairs. 
        /// </summary>
        public IEnumerable<MemoryItemModel> List(string prefix) =>
            Entries.Where(kv => kv.Key.StartsWith(prefix)).Select(kv => new MemoryItemModel
            {
                Key = kv.Key,
                Value = kv.Value
            });

        /// <summary>
        /// Removes all entries from the collection.
        /// This is useful especially for worker memory, where we want to Clear private memory after each request/response cycle.
        /// </summary>
        internal void Clear() =>
            Entries.Clear();

        #endregion
    }
}
