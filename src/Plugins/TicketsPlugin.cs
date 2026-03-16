using Orgentics.Core;
using Orgentics.Infra.Logging;
using Microsoft.SemanticKernel;
using System.ComponentModel;

namespace Orgentics.Plugins
{
    [Description("Plugin for managing support tickets")]
    class TicketsPlugin(IAgentContext context) : IPlugin
    {
        [KernelFunction("open")]
        [Description("Opens a new ticket with the given message and target agent role, returning the new ticket ID. The ticket is associated with the given conversation ID")]
        public Guid Open(Guid conversationId, string message, string targetRoleName)
        {
            Permissions.Agent.ThrowIfCannotUsePlugin(context, "tickets");
            Log.PluginFunction(context, "tickets", "open", new { message, targetRoleName });

            return Tickets.Open(conversationId, message, context.Role.Name, targetRoleName);
        }

        [KernelFunction("answer")]
        [Description("Answers a ticket with the given message and target agent role")]
        public void Answer(Guid ticketId, string message, string targetRoleName)
        {
            Permissions.Agent.ThrowIfCannotUsePlugin(context, "tickets");
            Log.PluginFunction(context, "tickets", "answer", new { ticketId, message, targetRoleName });

            Tickets.Answer(context.Role.Organization, ticketId, message, context.Role.Name, targetRoleName, close: false);
        }

        [KernelFunction("answer_and_close")]
        [Description("Answers a ticket with the given message and target agent role, then closes it")]
        public void AnswerAndClose(Guid ticketId, string message, string targetRoleName)
        {
            Permissions.Agent.ThrowIfCannotUsePlugin(context, "tickets");
            Log.PluginFunction(context, "tickets", "answer_and_close", new { ticketId, message, targetRoleName });

            Tickets.Answer(context.Role.Organization, ticketId, message, context.Role.Name, targetRoleName, close: true);
        }
    }
}
