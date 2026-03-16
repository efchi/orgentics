using Orgentics.Infra.Logging;
using Orgentics.Infra.Sync;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Connectors.OpenAI;
using System.Collections.Concurrent;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Orgentics.Core
{
    /// <summary>
    /// Model class for Organization Roles, used to create actual Role instances inside an Organization.
    /// </summary>
    public class RoleModel(
        string name, 
        string description, 
        string prompt, 
        IEnumerable<string> allowedPlugins, 
        IEnumerable<string> allowedInboundRoles, 
        bool allowedToNotifyUser, 
        PromptExecutionSettings? modelOptions = default,
        Work<IMessage, Role>? work = default)
    {
        public string Name { get; } = name;
        public string Description { get; } = description;
        public string Prompt { get; } = prompt;
        public IEnumerable<string> AllowedPlugins { get; } = allowedPlugins;
        public IEnumerable<string> AllowedInboundRoles { get; } = allowedInboundRoles;
        public bool AllowedToNotifyUser { get; } = allowedToNotifyUser;
        public PromptExecutionSettings ModelOptions { get; init; } = modelOptions ?? Settings.DefaultModelOptions;
        public Work<IMessage, Role> Work { get; } = work ?? Role.DefaultWork;
    }

    /// <summary>
    /// Represents an Organization.
    /// </summary>
    public class Organization
    {
        public Guid Id { get; }
        public string Name { get; }
        public string Description { get; }
        public string SystemPrompt { get; }
        public Dictionary<string, Role> Roles { get; }

        #region Instance Management

        static readonly ConcurrentDictionary<Guid, Organization> Instances = new();

        /// <summary>
        /// Creates a new Organization.
        /// </summary>
        public static Organization Create(string systemPrompt, string name, string description, IEnumerable<RoleModel> roles)
        {
            Organization organization;
            Guid id;
            do 
            {
                id = Guid.NewGuid(); 
                organization = new Organization(id, systemPrompt, name, description, roles);
            } 
            while (!Instances.TryAdd(id, organization));

            Log.Info($"Initialized Organization {organization.Name} with the following roles:");
            foreach (var role in organization.Roles.Values)
            {
                Log.Info($"- {role.Name}: {role.Description}");
                Log.Debug($"  <- Permissions/Inbound: {string.Join(", ", role.AllowedInboundRoles)}");
                Log.Debug($"  -> Permissions/Outbound (Computed): {role.AllowedOutboundRoles}");
                Log.Debug($"  -> Permissions/Outbound/User: {role.AllowedToNotifyUser}");
            }
            return organization;
        }

        private Organization(Guid id, string systemPrompt, string name, string description, IEnumerable<RoleModel> roles)
        {
            Id = id;
            Name = name;
            Description = description;
            SystemPrompt = systemPrompt;

            // Creating Roles.
            Roles = [];
            foreach (var role in roles)
                TryAddRole(role);

            // Updating prompt to provide agents with allowed outbound roles ("You can interact with...").
            
            string allRoles = string.Join(", ", Roles.Keys);
            foreach (var role in Roles.Values)
            {
                var allowedOutboundRoles = string.Join(", ", Permissions.Helpers.GetAllowedOutboundRoles(role));
                var finalPrompt = GetFinalPrompt(role, allRoles, allowedOutboundRoles);
                role.SetPrompt(finalPrompt);
                role.SetAllowedOutboundRoles(allowedOutboundRoles);
            }
        }

        /// <summary>
        /// Creates a Role adding it to the Organization.
        /// </summary>
        void TryAddRole(RoleModel r)
        {
            var prompt = GetInitialPrompt(r);
            var role = new Role(this, r.Name, r.Description, prompt, r.AllowedPlugins, r.AllowedInboundRoles, r.AllowedToNotifyUser, r.Work, r.ModelOptions);

            if (!Roles.TryAdd(r.Name, role))
                throw new InvalidOperationException($"Role with name '{r.Name}' already exists in organization '{Name}'");
        }

        /// <summary>
        /// Generates the initial prompt for a Role.
        /// </summary>
        string GetInitialPrompt(RoleModel role) => SystemPrompt
            .Replace("{{v-org-name}}", Name)
            .Replace("{{v-org-description}}", Description)
            .Replace("{{v-role-name}}", role.Name)
            .Replace("{{v-role-prompt}}", role.Prompt)
            .Replace("{{v-allowed-to-notify-user}}", role.AllowedToNotifyUser ? "are" : "are not");

        /// <summary>
        /// Generates the final prompt for a Role, computed after all Roles have been created. 
        /// </summary>
        static string GetFinalPrompt(Role role, string allRoles, string allowedOutboundRoles) =>
            role.Prompt
               .Replace("{{v-org-roles}}", allRoles)
               .Replace("{{v-allowed-outbound-roles}}", allowedOutboundRoles);

        #endregion

        #region Message Dispatch Logic

        /// <summary>
        /// Gets a Role by name, throwing if not found. Used internally for dispatching messages to target Roles. 
        /// </summary>
        internal Role GetRole(string roleName)
        {
            if (!Roles.TryGetValue(roleName, out var role))
                throw new InvalidOperationException($"Target role '{roleName}' not found inside organization '{Name}'");

            return role;
        }

        /// <summary>
        /// Used by Users to invoke Organization Roles.
        /// </summary>
        public void UserInvoke(Conversation conversation, object payload)
        {
            // Validating roles.
            var sourceUserId = conversation.SourceUserId;
            var targetRoleName = conversation.TargetRole.Name;

            if (!sourceUserId.StartsWith(Permissions.UserPrefix))
                throw new ArgumentException($"Invalid user ID format. User IDs must start with '{Permissions.UserPrefix}:'.", nameof(sourceUserId));

            var targetRole = GetRole(targetRoleName);

            // Checking permissions.
            if (!Permissions.User.CanInvoke(sourceUserId, targetRole))
                throw new InvalidOperationException($"Role '{sourceUserId}' is not allowed to invoke role '{targetRole.Name}'");

            var message = new UserMessage(conversation, payload);
            targetRole.Invoke(message);
        }

        /// <summary>
        /// Used by Agents to invoke Organization Roles.
        /// </summary>
        internal void AgentInvoke(Guid ticketId, string sourceRoleName, string targetRoleName, object payload)
        {
            // Validating roles.
            var sourceRole = GetRole(sourceRoleName);
            var targetRole = GetRole(targetRoleName);

            // Checking permissions.
            if (!Permissions.Agent.CanInvoke(sourceRole, targetRole))
                throw new InvalidOperationException($"Role '{sourceRole.Name}' is not allowed to invoke role '{targetRole.Name}'");

            var message = new AgentMessage(ticketId, sourceRole.Name, targetRole.Name, payload);
            targetRole.Invoke(message);
        }

        /// <summary>
        /// Used by partner Organizations for B2B inbound communication.
        /// </summary>
        public void PartnerInvoke() =>
            throw new NotImplementedException();

        #endregion

        #region Organization Spec Parsing

        /// <summary>
        /// Parses an organization from a Markdown string, based on the structure of template/organization.md.
        /// Generated by GitHub Copilot. Ugly, but it works.
        /// </summary>
        public static Organization FromMarkdown(string markdown)
        {
            // Extract organization name
            var orgNameMatch = Regex.Match(markdown, @"#\s+Organization:\s+`(.+?)`");
            var organizationName = orgNameMatch.Success ? orgNameMatch.Groups[1].Value : "Unknown Organization";

            // Extract organization description
            var orgDescriptionMatch = Regex.Match(markdown, @"###\s+Description\s+```\s*\n(.+?)\n```", RegexOptions.Singleline);
            var organizationDescription = orgDescriptionMatch.Success ? orgDescriptionMatch.Groups[1].Value.Trim() : string.Empty;

            // Extract system prompt
            var systemPromptMatch = Regex.Match(markdown, @"###\s+System Prompt\s+```\s*\n(.+?)\n```", RegexOptions.Singleline);
            var systemPrompt = systemPromptMatch.Success ? systemPromptMatch.Groups[1].Value.Trim() : string.Empty;

            // Extract all roles
            var roleMatches = Regex.Matches(markdown, @"###\s+Role:\s+`(.+?)`\s+####\s+Description\s+```\s*\n(.+?)\n```\s+####\s+Prompt\s+```\s*\n(.+?)\n```", RegexOptions.Singleline);
            var roles = new List<RoleModel>();

            foreach (Match roleMatch in roleMatches)
            {
                var roleName = roleMatch.Groups[1].Value.Trim();
                var roleDescription = roleMatch.Groups[2].Value.Trim();
                var rolePrompt = roleMatch.Groups[3].Value.Trim();

                // Find the section for this specific role
                var roleStartIndex = roleMatch.Index;
                var nextRoleMatch = Regex.Match(markdown.Substring(roleStartIndex + roleMatch.Length), @"###\s+Role:");
                var roleEndIndex = nextRoleMatch.Success
                    ? roleStartIndex + roleMatch.Length + nextRoleMatch.Index
                    : markdown.Length;
                var roleSection = markdown.Substring(roleStartIndex, roleEndIndex - roleStartIndex);

                // Extract allowed inbound roles
                var inboundRolesMatch = Regex.Matches(roleSection, @"#####\s+Allowed Inbound Roles\s+((?:[-\s]*`[^`]+`\s*\n?)+)", RegexOptions.Singleline);
                var allowedInboundRoles = new List<string>();
                if (inboundRolesMatch.Count > 0)
                {
                    var inboundSection = inboundRolesMatch[0].Groups[1].Value;
                    var inboundMatches = Regex.Matches(inboundSection, @"`([^`]+)`");
                    foreach (Match match in inboundMatches)
                        allowedInboundRoles.Add(match.Groups[1].Value);
                }

                // Extract can notify user
                var notifyUserMatch = Regex.Match(roleSection, @"#####\s+Can Notify User\s+`(.+?)`");
                var allowedToNotifyUser = notifyUserMatch.Success &&
                    (notifyUserMatch.Groups[1].Value.Trim().Equals("true", StringComparison.OrdinalIgnoreCase) ||
                     notifyUserMatch.Groups[1].Value.Trim().Equals("yes", StringComparison.OrdinalIgnoreCase));

                // Extract allowed plugins
                var pluginsMatch = Regex.Matches(roleSection, @"#####\s+Allowed Plugins\s+((?:[-\s]*`[^`]+`\s*\n?)+)", RegexOptions.Singleline);
                var allowedPlugins = new List<string>();
                if (pluginsMatch.Count > 0)
                {
                    var pluginsSection = pluginsMatch[0].Groups[1].Value;
                    var pluginMatches = Regex.Matches(pluginsSection, @"`([^`]+)`");
                    foreach (Match match in pluginMatches)
                        allowedPlugins.Add(match.Groups[1].Value);
                }

                // Extract model options (if present)
                OpenAIPromptExecutionSettings? modelOptions = null;
                if (roleSection.Contains("#### Model Options"))
                {
                    modelOptions = new OpenAIPromptExecutionSettings
                    {
                        FunctionChoiceBehavior = FunctionChoiceBehavior.Required()
                    };

                    var providerMatch = Regex.Match(roleSection, @"\|\s*`Provider`\s*\|\s*`([^`]+)`\s*\|");
                    var modelIdMatch = Regex.Match(roleSection, @"\|\s*`ModelId`\s*\|\s*`([^`]+)`\s*\|");
                    var reasoningMatch = Regex.Match(roleSection, @"\|\s*`ReasoningEffort`\s*\|\s*`([^`]+)`\s*\|");
                    var temperatureMatch = Regex.Match(roleSection, @"\|\s*`Temperature`\s*\|\s*`([^`]+)`\s*\|");
                    var topPMatch = Regex.Match(roleSection, @"\|\s*`TopP`\s*\|\s*`([^`]+)`\s*\|");
                    var frequencyMatch = Regex.Match(roleSection, @"\|\s*`FrequencyPenalty`\s*\|\s*`([^`]+)`\s*\|");
                    var maxTokensMatch = Regex.Match(roleSection, @"\|\s*`MaxTokens`\s*\|\s*`([^`]+)`\s*\|");

                    if (modelIdMatch.Success)
                        modelOptions.ModelId = modelIdMatch.Groups[1].Value.Trim();
                    if (reasoningMatch.Success)
                        modelOptions.ReasoningEffort = reasoningMatch.Groups[1].Value.Trim();
                    if (temperatureMatch.Success && double.TryParse(temperatureMatch.Groups[1].Value.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var temp))
                        modelOptions.Temperature = temp;
                    if (topPMatch.Success && double.TryParse(topPMatch.Groups[1].Value.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var topP))
                        modelOptions.TopP = topP;
                    if (frequencyMatch.Success && double.TryParse(frequencyMatch.Groups[1].Value.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var freq))
                        modelOptions.FrequencyPenalty = freq;
                    if (maxTokensMatch.Success && int.TryParse(maxTokensMatch.Groups[1].Value.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var maxTokens))
                        modelOptions.MaxTokens = maxTokens;
                }

                var roleModel = new RoleModel(
                    name: roleName,
                    description: roleDescription,
                    prompt: rolePrompt,
                    allowedPlugins: allowedPlugins,
                    allowedInboundRoles: allowedInboundRoles,
                    allowedToNotifyUser: allowedToNotifyUser,
                    modelOptions: modelOptions);

                roles.Add(roleModel);
            }

            return Create(systemPrompt, organizationName, organizationDescription, roles);
        }

        #endregion
    }
}
