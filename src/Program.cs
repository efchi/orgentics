using Orgentics.Core;
using Orgentics.Infra.Logging;

namespace Orgentics
{
    // Testing:
    // 1. hello, i need help performing a complex computation: 42!
    // 2. can you tell what is the result of the last operation?

    internal class Program
    {
        static void Main(string[] args)
        {
            Log.Info("Hello, Agents!");
            Settings.Initialize();
            Settings.EnsureOpenAIApiKey();
            
            var orgSpec = File.ReadAllText("_data/test/organization.md");
            var myOrganization = Organization.FromMarkdown(orgSpec);

            var userId = "$user:fefe";
            var conversation = Conversation.GetOrAddFirst(userId, myOrganization, "frontoffice");
            Output.WriteLine($"Conversation ID: {conversation.Id}", ConsoleColor.Red);

            // Human interaction.
            do
            {
                Console.Write("User > ");
                
                var input = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(input))
                    continue;

                myOrganization.UserInvoke(conversation, input);
            }
            while (true);
        }

        // Manual reference for how to create an Organization without using the markdown parser.
        static Organization GetTestOrganizationManual()
        {
            var systemPrompt = File.ReadAllText("_data/test/system-prompt.md");
            string frontofficeRole = "Frontoffice";
            string projectManagerRole = "Project-Manager";
            string scientistRole = "Scientist";

            return Organization.Create(systemPrompt,
                name: "Thinkers-Corp",
                description: "A leading company in innovative solutions.",
                roles:
                [
                    new(name: frontofficeRole,
                        allowedPlugins: ["$plugin:*"],
                        allowedInboundRoles: ["$user:*", "$role:*"],
                        allowedToNotifyUser: true,
                        description: "Frontoffice for incoming requests.",
                        prompt:
                            "Your name is Rudolph, you are the Frontoffice of the company. " +
                            "Your role is to receive incoming requests from users, identify the correct collegue and forward each request accordingly. " +
                            "You will be notified by a colleague when a request is fulfilled. Then, you have to update the user accordingly. "),

                    new(name: projectManagerRole,
                        allowedPlugins: ["$plugin:*"],
                        allowedInboundRoles: [frontofficeRole],
                        allowedToNotifyUser: false,
                        description: "Project Manager for planning activities.",
                        prompt:
                            "Your name is Peter, you are the Project Manager of the company. " +
                            "Your role is to receive incoming tickets (calendar scheduling requests) and plan for activities accordingly. "),

                    new(name: scientistRole,
                        allowedPlugins: ["$plugin:*"],
                        allowedInboundRoles: [frontofficeRole],
                        allowedToNotifyUser: false,
                        description: "Scientist for research, analysis and computation.",
                        prompt:
                            "Your name is Samantha, you are the Scientist of the company. " +
                            "Your role is to receive incoming tickets (research, analysis and computation requests) and work on them accordingly. ")
                ]);
        }
    }   
}
