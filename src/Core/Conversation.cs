using Microsoft.SemanticKernel.ChatCompletion;
using System.Collections.Concurrent;

namespace Orgentics.Core
{
    public class Conversation
    {
        public Guid Id { get; }
        public string SourceUserId { get; }
        public Role TargetRole { get; }
        public ChatHistory History { get; private set; }

        #region Instance Management

        // Keeping conversations in memory for now.
        static readonly ConcurrentDictionary<Guid, Conversation> Instances = new();

        private Conversation(Guid id, string userId, Role role, ChatHistory history)
        {
            Id = id;
            SourceUserId = userId;
            TargetRole = role;
            History = history;
        }

        /// <summary>
        /// Get all conversations.
        /// </summary>
        public static IEnumerable<Conversation> GetAll() =>
            [.. Instances.Values];

        /// <summary>
        /// Get a conversation by ID.
        /// </summary>
        public static bool Get(Guid id, out Conversation? conversation) =>
            Instances.TryGetValue(id, out conversation);

        /// <summary>
        /// Get all conversations by Role. 
        /// </summary>
        public static IEnumerable<Conversation> Get(Role role) =>
            Instances.Values.Where(c => c.TargetRole.Name == role.Name);

        /// <summary>
        /// Get all conversations by User and Role.
        /// </summary>
        public static IEnumerable<Conversation> Get(string userId, Role role) =>
            Instances.Values.Where(c => c.SourceUserId == userId && c.TargetRole.Name == role.Name);

        /// <summary>
        /// Get the first conversation between a user and a role, or create one if it doesn't exist.
        /// Note: this method is used for debugging convenience; it is to be dismissed.
        /// </summary>
        public static Conversation GetOrAddFirst(string userId, Organization organization, string roleName)
        {
            // Beware: this is not atomic/thread-safe.
            var role = organization.GetRole(roleName);
            return Get(role).FirstOrDefault() ?? Create(userId, role);
        }

        /// <summary>
        /// Create a new conversation between a user and a role, initializing the chat history with the role's prompt.
        /// </summary>
        static Conversation Create(string userId, Role role)
        {
            var history = new ChatHistory();
            history.AddSystemMessage(role.Prompt);
            
            Conversation conversation; 
            Guid id;
            do 
            {
                id = Guid.NewGuid();
                conversation = new Conversation(id, userId, role, history);
            }
            while (!Instances.TryAdd(conversation.Id, conversation));

            // Adding Conversation ID to the history, to allow the agent to associate the newly created ticket with the current conversation (see. TicketsPlugin.Open).
            conversation.History.AddSystemMessage($"This is a conversation between user '{userId}' and role '{role.Name}'. Conversation ID: {conversation.Id}");
            return conversation;
        }

        internal void CleanHistory() 
        {
            History = [.. History.Where(h => h.Content != null && h.Content != "OK")];
        }

        #endregion
    }
}
