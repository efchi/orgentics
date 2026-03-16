using Orgentics.Infra.Logging;

namespace Orgentics.Core
{
    public class Permissions
    {
        public const string UserPrefix = "$user";
        public const string AnyUser = $"{UserPrefix}:*";
        public const string AnyRole = "$role:*";
        public const string AnyPlugin = "$plugin:*";

        public static class User
        {
            /// <summary>
            /// Indicates whether a User can invoke the target Role.
            /// </summary>
            internal static bool CanInvoke(string userId, Role targetRole)
            {
                if (!userId.StartsWith(UserPrefix))
                    throw new ArgumentException($"Invalid user ID format. User IDs must start with '{UserPrefix}:'.", nameof(userId));

                return targetRole.AllowedInboundRoles.Contains(AnyUser) || targetRole.AllowedInboundRoles.Contains(userId);
            }
        }

        internal static class Agent 
        {
            /// <summary>
            /// Indicates whether a Role can use the specified plugin. 
            /// </summary>
            internal static bool CanUsePlugin(Role sourceRole, string pluginName) =>
                sourceRole.AllowedPlugins.Contains(AnyPlugin) || sourceRole.AllowedPlugins.Contains(pluginName);

            /// <summary>
            /// Indicates whether a Role can invoke another Role.
            /// </summary>
            internal static bool CanInvoke(Role sourceRole, Role targetRole) =>
                sourceRole.Organization.Name == targetRole.Organization.Name &&
                (targetRole.AllowedInboundRoles.Contains(AnyRole) || targetRole.AllowedInboundRoles.Contains(sourceRole.Name));

            /// <summary>
            /// Throws an exception if the Role in the context cannot use the specified plugin. 
            /// </summary>
            internal static void ThrowIfCannotUsePlugin(IAgentContext context, string pluginName) =>
                ThrowIfCannotUsePlugin(context.Role, pluginName);

            /// <summary>
            /// Throws an exception if the Role cannot use the specified plugin. 
            /// </summary>
            internal static void ThrowIfCannotUsePlugin(Role sourceRole, string pluginName)
            {
                if (!CanUsePlugin(sourceRole, pluginName))
                {
                    Log.Info($"Role {sourceRole.Name} attempted to use plugin {pluginName} without permission.");
                    throw new UnauthorizedAccessException("You do not have permission to use this plugin.");
                }
            }
        }

        internal static class Helpers
        {
            /// <summary>
            /// Gets the list of Role names that the source Role is allowed to invoke (reverse of AllowedInboundRoles).
            /// This is used during prompt building, to provide the agent with the list of possible target Roles it can invoke.
            /// </summary>
            internal static IEnumerable<string> GetAllowedOutboundRoles(Role sourceRole) => [.. sourceRole.Organization.Roles.Values
                .Where(r => r.Name != sourceRole.Name)
                .Where(r => r.AllowedInboundRoles.Contains(AnyRole) || r.AllowedInboundRoles.Contains(sourceRole.Name))
                .Select(r => r.Name)];
        }
    }
}
