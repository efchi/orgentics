using Orgentics.Core;
using Orgentics.Infra.Logging;
using Microsoft.SemanticKernel;
using System.ComponentModel;

namespace Orgentics.Plugins
{
    public class RoleModel
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
    }
    
    class RolesPlugin(IAgentContext context) : IPlugin
    {
        [KernelFunction("list")]
        [Description("Lists all available roles with their descriptions")]
        public List<RoleModel> ListRoles()
        {
            Permissions.Agent.ThrowIfCannotUsePlugin(context, "roles");
            Log.PluginFunction(context, "roles", "list");

            List<RoleModel> model = [..context.Role.Organization.Roles.Values.Select(i => new RoleModel
            {
                Name = i.Name,
                Description = i.Description
            })];
            return model;
        } 
    }    
}
