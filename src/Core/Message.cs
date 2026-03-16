namespace Orgentics.Core
{
    /// <summary>
    /// Represent a Message passed to a worker Role. 
    /// </summary>
    /// 
    public interface IMessage
    { }

    public class UserMessage(Conversation conversation, object content) : IMessage
    {
        public Conversation Conversation { get; } = conversation;
        public object Payload { get; } = content;
        public DateTime CreatedUtc { get; } = DateTime.UtcNow;
    }

    public class AgentMessage(Guid ticketId, string sourceRoleName, string targetRoleName, object content) : IMessage
    {
        public Guid TicketId { get; } = ticketId;
        public string SourceRoleName { get; } = sourceRoleName;
        public string TargetRoleName { get; } = targetRoleName;
        public object Payload { get; } = content;
        public DateTime CreatedUtc { get; } = DateTime.UtcNow;
    }
}
