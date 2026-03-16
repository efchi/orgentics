using Orgentics.Plugins;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using System.Collections.Concurrent;

namespace Orgentics.Core
{
    static class Engine
    {
        /// <summary>
        /// Chats with a Role, using its own Kernel and configuration (plugins, permissions, options, etc).
        /// </summary>
        public static ChatMessageContent Chat(Role role, ChatHistory history)
        {
            var roleKernel = GetRoleKernel(role);
            var chatClient = roleKernel.GetRequiredService<IChatClient>();

            var result = chatClient
                .AsChatCompletionService()
                .GetChatMessageContentAsync(
                    history,
                    executionSettings: role.ModelOptions,
                    kernel: roleKernel)
                .GetAwaiter()
                .GetResult();

            return result;
        }

        #region Internals

        // Each Role has its own Kernel instance with its specific configuration.
        static readonly ConcurrentDictionary<Role, Kernel> KernelInstances = new();

        static Kernel GetRoleKernel(Role role)
        {
            // Caching Role Kernels.
            return KernelInstances.GetOrAdd(role, (role) =>
            {
                // Getting a transient Kernel instance (see Setup() below).
                var kernel = ServiceProvider.GetRequiredService<Kernel>();

                // Context class passed to plugins.
                var context = new AgentContext
                {
                    WorkerId = Environment.CurrentManagedThreadId,
                    Role = role
                };

                // Registering plugins based on Role permissions.

                if (Permissions.Agent.CanUsePlugin(role, "roles"))
                    kernel.Plugins.AddFromObject(new RolesPlugin(context), "roles");

                if (Permissions.Agent.CanUsePlugin(role, "memory"))
                    kernel.Plugins.AddFromObject(new MemoryPlugin(context), "memory");

                if (Permissions.Agent.CanUsePlugin(role, "tickets"))
                    kernel.Plugins.AddFromObject(new TicketsPlugin(context), "tickets");

                if (Permissions.Agent.CanUsePlugin(role, "users"))
                    kernel.Plugins.AddFromObject(new UsersPlugin(context), "users");

                return kernel;
            });
        }

        // Setup is called on the first reference to ServiceProvider, that is,
        // on the first GetRoleKernel call inside Chat, the first time Chat is called.
        static readonly ServiceProvider ServiceProvider = Setup();

        // This initializes SK, registering a Kernel as a transient service.
        // A Kernel is than instantiated in GetRoleKernel() above.
        // This allows to have different configurations per-Role.
        public static ServiceProvider Setup()
        {
            Console.WriteLine("Semantic Kernel Engine Setup...");

            // DI Setup.
            var services = new ServiceCollection();

            services.AddTransient(serviceProvider =>
            {
                var builder = Kernel.CreateBuilder();
                builder.AddOpenAIChatClient(Settings.DefaultModelId, Settings.OpenAIApiKey);
                var kernel = builder.Build();
                return kernel;
            });

            var serviceProvider = services.BuildServiceProvider();
            return serviceProvider;
        }

        #endregion
    }
}
