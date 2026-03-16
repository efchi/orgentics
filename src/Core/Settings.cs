using Orgentics.Infra.Logging;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Connectors.OpenAI;

namespace Orgentics.Core
{
    internal class Settings
    {
        internal static string OpenAIApiKey { get; private set; } = string.Empty;

        private static readonly string OpenAIApiKeyDir = "_data/secrets";
        private static readonly string OpenAIApiKeyPath = Path.Combine(OpenAIApiKeyDir, "openai.txt");

        internal static readonly string DefaultModelId = "gpt-4o";

        internal static readonly OpenAIPromptExecutionSettings DefaultModelOptions = new()
        {
            // Forcing the use of function calls.
            FunctionChoiceBehavior = FunctionChoiceBehavior.Required(),

            // Use this to override the ModelId passed during DI Setup (DefaultModelId).
            ModelId = DefaultModelId,

            // Parameters used for fine-tuning.
            ReasoningEffort = "medium",
            Temperature = 0.5,
            TopP = 0.5,
            FrequencyPenalty = 0,
            MaxTokens = 2048
        };

        internal static void Initialize()
        {
            if (File.Exists(OpenAIApiKeyPath))
                OpenAIApiKey = File.ReadAllText(OpenAIApiKeyPath).Trim();
        }

        internal static void EnsureOpenAIApiKey()
        {
            while (string.IsNullOrWhiteSpace(OpenAIApiKey))
            {
                Output.WriteLine("Please enter your OpenAI API Key: ", ConsoleColor.Red);

                var apiKey = Console.ReadLine()?.Trim() ?? string.Empty;
                if (string.IsNullOrWhiteSpace(apiKey))
                    continue;

                if (!Directory.Exists(OpenAIApiKeyDir))
                    Directory.CreateDirectory(OpenAIApiKeyDir);
                
                File.WriteAllText(OpenAIApiKeyPath, apiKey);
                OpenAIApiKey = apiKey;
                
                Output.WriteLine("API Key saved successfully!", ConsoleColor.Green);
            }
        }
    }
}
