using Orgentics.Core;
using Orgentics.Infra.Logging;
using Microsoft.SemanticKernel;
using System.ComponentModel;

namespace Orgentics.Plugins
{
    [Description("Plugin for managing agent memory with different scopes: private, shared, and global")]
    class MemoryPlugin(IAgentContext context) : IPlugin
    {
        [KernelFunction("get")]
        [Description("Reads a value from memory. Use memoryType = 0:private, 1:shared, 2:global")]
        public string? Get(int memoryType, string key)
        {
            Permissions.Agent.ThrowIfCannotUsePlugin(context, "memory");
            Log.PluginFunction(context, "memory", "get", new { memoryType, key });

            return memoryType switch
            {
                0 => Memory.OfWorker(context.WorkerId).Get(key),
                1 => Memory.OfRole(context.Role.Organization.Id, context.Role.Name).Get(key),
                2 => Memory.OfOrganization(context.Role.Organization.Id).Get(key),
                _ => throw new ArgumentException("Invalid memory type", nameof(memoryType)),
            };
        }

        [KernelFunction("set")]
        [Description("Creates or updates a value into memory. Use memoryType = 0:private, 1:shared, 2:global")]
        public bool Set(int memoryType, string key, string value)
        {
            Permissions.Agent.ThrowIfCannotUsePlugin(context, "memory");
            Log.PluginFunction(context, "memory", "set", new { memoryType, key, value });
            
            return memoryType switch
            {
                0 => Memory.OfWorker(context.WorkerId).Set(key, value),
                1 => Memory.OfRole(context.Role.Organization.Id, context.Role.Name).Set(key, value),
                2 => Memory.OfOrganization(context.Role.Organization.Id).Set(key, value),
                _ => throw new ArgumentException("Invalid memory type", nameof(memoryType)),
            };
        }

        [KernelFunction("unset")]
        [Description("Deletes a value from memory. Use memoryType = 0:private, 1:shared, 2:global")]
        public bool Unset(int memoryType, string key)
        {
            Permissions.Agent.ThrowIfCannotUsePlugin(context, "memory");
            Log.PluginFunction(context, "memory", "unset", new { memoryType, key });

            return memoryType switch
            {
                0 => Memory.OfWorker(context.WorkerId).Unset(key),
                1 => Memory.OfRole(context.Role.Organization.Id, context.Role.Name).Unset(key),
                2 => Memory.OfOrganization(context.Role.Organization.Id).Unset(key),
                _ => throw new ArgumentException("Invalid memory type", nameof(memoryType)),
            };
        }

        [KernelFunction("list")]
        [Description("Retrieves all key-value pairs in memory, filtering keys by prefix. Use memoryType = 0:private, 1:shared, 2:global")]
        public List<MemoryItemModel> List(int memoryType, string? prefix)
        {
            Permissions.Agent.ThrowIfCannotUsePlugin(context, "memory");
            Log.PluginFunction(context, "memory", "list", new { memoryType, prefix });

            return [..memoryType switch
            {
                0 => Memory.OfWorker(context.WorkerId).List(prefix ?? string.Empty),
                1 => Memory.OfRole(context.Role.Organization.Id, context.Role.Name).List(prefix ?? string.Empty),
                2 => Memory.OfOrganization(context.Role.Organization.Id).List(prefix ?? string.Empty),
                _ => throw new ArgumentException("Invalid memory type", nameof(memoryType)),
            }];
        }
    }
}
