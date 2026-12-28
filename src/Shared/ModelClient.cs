using System.ClientModel;
using Microsoft.Extensions.AI;
using OpenAI;

namespace Shared;

/// <summary>
/// Connects the lessons to a language model. Any service with an OpenAI-compatible
/// chat API works: OpenRouter, Ollama on your own machine, OpenAI, Azure OpenAI, and others.
/// </summary>
public static class ModelClient
{
    public static IChatClient Create()
    {
        // The defaults use OpenRouter. Only the API key has no default, because it is secret.
        var endpoint = new Uri(Read("AI_ENDPOINT", "https://openrouter.ai/api/v1"));
        string model = Read("AI_MODEL", "deepseek/deepseek-v4.1-flash-1214");
        string apiKey = Read("AI_API_KEY", string.Empty);

        if (apiKey.Length == 0)
        {
            // A model on your own computer, such as Ollama, needs no key, but the client wants a value.
            apiKey = endpoint.IsLoopback
                ? "not-needed"
                : throw new InvalidOperationException(
                    "Set the AI_API_KEY environment variable to your API key, then restart Visual Studio or your terminal. See docs/setup.md.");
        }

        var options = new OpenAIClientOptions { Endpoint = endpoint };

        return new OpenAIClient(new ApiKeyCredential(apiKey), options)
            .GetChatClient(model)
            .AsIChatClient();
    }

    private static string Read(string name, string defaultValue)
    {
        string? value = Environment.GetEnvironmentVariable(name);
        return string.IsNullOrWhiteSpace(value) ? defaultValue : value;
    }
}
