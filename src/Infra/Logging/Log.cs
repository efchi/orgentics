using Orgentics.Core;
using System.Text.Json;

namespace Orgentics.Infra.Logging
{
    internal class Log
    {
        public static void PluginFunction(IAgentContext context, string pluginName, string functionName) =>
            PluginFunction(context.Role, pluginName, functionName);
        public static void PluginFunction(IAgentContext context, string pluginName, string functionName, object? @params) =>
            PluginFunction(context.Role, pluginName, functionName, @params);
        public static void PluginFunction(Role role, string pluginName, string functionName) =>
            PluginFunction(role, pluginName, functionName, null);
        public static void PluginFunction(Role role, string pluginName, string functionName, object? @params) 
        {
            Output.WriteLine($":: {role.Name} calling {pluginName}_{functionName}", ConsoleColor.Cyan);
            Output.WriteLine($">> {JsonSerializer.Serialize(@params)}", ConsoleColor.DarkCyan);
        }

        public static void AgentWakeup(Role role, IMessage message)
        {
            switch (message)
            {
                case UserMessage userMessage:
                    Output.WriteLine($":: {role.Name} woke-up by {userMessage.Conversation.SourceUserId}", ConsoleColor.Yellow);
                    Output.WriteLine($">> {JsonSerializer.Serialize(userMessage.Payload)}", ConsoleColor.DarkYellow);
                    break;
                case AgentMessage agentMessage:
                    Output.WriteLine($":: {role.Name} woke-up by {agentMessage.SourceRoleName}", ConsoleColor.Yellow);
                    Output.WriteLine($">> {JsonSerializer.Serialize(agentMessage.Payload)}", ConsoleColor.DarkYellow);
                    break;
                default:
                    throw new NotSupportedException($"Unsupported message type {message.GetType().Name}");
            }
        }

        public static void AgentResponse(Role role, string? message)
        {
            Output.WriteLine($":: {role.Name} terminated", ConsoleColor.White);
            Output.WriteLine($">> {message}", message == "OK" ? ConsoleColor.Gray : ConsoleColor.Red);
        }

        public static void UserNotify(Role role, string message)
        {
            Output.WriteLine($":: {role.Name} notified user", ConsoleColor.Green);
            Output.WriteLine($">> {message}", ConsoleColor.DarkGreen);
        }

        public static void Info(string message)
        {
            Output.WriteLine(message, ConsoleColor.White);
        }

        public static void Debug(string message)
        {
            Output.WriteLine(message, ConsoleColor.Gray);
        }
    }
}
