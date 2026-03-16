using Orgentics.Infra.Logging;
using Orgentics.Infra.Sync;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;

namespace Orgentics.Core
{
    public class Role
    {
        public Organization Organization { get; init; }
        public string Name { get; }
        public string Description { get; init; }
        public string Prompt { get; private set; }
        public IEnumerable<string> AllowedPlugins { get; }
        public IEnumerable<string> AllowedInboundRoles { get; }
        public bool AllowedToNotifyUser { get; }
        public string? AllowedOutboundRoles { get; private set; }
        internal PromptExecutionSettings ModelOptions { get; init; }
        private Pool<IMessage, Role> Pool { get; }
        
        #region Instance Management

        internal Role(Organization org, string name, string description, string prompt, IEnumerable<string> allowedPlugins, IEnumerable<string> allowedInboundRoles, bool allowedToNotifyUser, Work<IMessage, Role> work, PromptExecutionSettings options)
        {
            Organization = org;
            Name = name;
            Description = description;
            Prompt = prompt;
            ModelOptions = options;
            AllowedPlugins = allowedPlugins;
            AllowedInboundRoles = allowedInboundRoles;
            AllowedToNotifyUser = allowedToNotifyUser;
            Pool = new Pool<IMessage, Role>(this, work);
            Pool.Spawn(1);
            Pool.Start();
        }

        internal void SetPrompt(string newPrompt) =>
            Prompt = newPrompt;

        internal void SetAllowedOutboundRoles(string allowedOuboundRoles) =>
            AllowedOutboundRoles = allowedOuboundRoles;

        #endregion

        #region Worker Logic

        internal void Invoke(IMessage message) =>
            Pool.Push(message);

        public static readonly Work<IMessage, Role> DefaultWork = (message, role, sw) =>
        {
            Log.AgentWakeup(role, message);

            ChatMessageContent? result;
            switch (message)
            {
                case UserMessage userMessage:
                    // Working on the first conversation between the user and the Role, for now.
                    var history = userMessage.Conversation.History;
                    history.AddUserMessage(userMessage.Payload?.ToString() ?? string.Empty);
                    result = Engine.Chat(role, history);
                    history.AddAssistantMessage(result.Content ?? string.Empty);
                    // Cleaning: removing function calls and intermediate responses.
                    userMessage.Conversation.CleanHistory();
                    break;

                case AgentMessage agentMessage:
                    // Agent communication works on temporary chat histories (data is persisted inside Tickets).
                    var tempHistory = new ChatHistory();
                    tempHistory.AddSystemMessage(role.Prompt);
                    if (agentMessage.Payload?.GetType() != typeof(string))
                        throw new InvalidOperationException();
                    tempHistory.AddSystemMessage(agentMessage.Payload?.ToString() ?? string.Empty);
                    // This is necessary to allow "front" agents to reconcile with the correct conversation.
                    if (role.Organization.GetRole(agentMessage.TargetRoleName).AllowedToNotifyUser)
                    {
                        if (!Tickets.Get(agentMessage.TicketId, out var ticket))
                            throw new InvalidOperationException($"Ticket {agentMessage.TicketId} not found");
                        tempHistory.AddSystemMessage($"Conversation ID: {ticket!.ConversationId}");
                    }
                    result = Engine.Chat(role, tempHistory);
                    break;

                default:
                    throw new NotSupportedException($"Unsupported message type {message.GetType().Name}");
            }

            Log.AgentResponse(role, result.Content);

            // Clearing short-term working memory.
            Memory.OfWorker(Environment.CurrentManagedThreadId).Clear();
            return true;
        };

        #endregion
    }
}
