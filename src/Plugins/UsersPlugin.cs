using Orgentics.Core;
using Orgentics.Infra.Logging;
using Microsoft.SemanticKernel;
using System.ComponentModel;

namespace Orgentics.Plugins
{
    [Description("Plugin for user requests notification")]
    class UsersPlugin(IAgentContext context) : IPlugin
    {
        [KernelFunction("notify")]
        [Description("Notifies the user about the status of its request. Requires the conversation ID (not ticket ID)")]
        public void Notify(Guid conversationId, string message)
        {
            Permissions.Agent.ThrowIfCannotUsePlugin(context, "users");
            Log.PluginFunction(context, "users", "notify", new { message });

            if (!context.Role.AllowedToNotifyUser)
                throw new InvalidOperationException($"Role {context.Role.Name} is not allowed to notify the user.");

            if (!Conversation.Get(conversationId, out var conversation)) // ticket!.
                throw new InvalidOperationException($"Conversation with ID {conversationId} not found.");

            conversation!.History.AddAssistantMessage(message); 
            Log.UserNotify(context.Role, message);
        }
    }
}
