namespace Orgentics.Core
{
    /// <summary>
    /// Represent the context of a worker Role.
    /// This is injected into plugins to provide information about the current executing Role.
    /// </summary>
    interface IAgentContext
    {
        public Role Role { get; }
        public int WorkerId { get; }
    }

    /// <summary>
    /// Represent the context of a worker Role.
    /// This is injected into plugins to provide information about the current executing Role.
    /// </summary>
    class AgentContext : IAgentContext
    {
        public Role Role { get; internal set; } = null!;
        public int WorkerId { get; internal set; }
    }
}
