using System.ClientModel;
using Microsoft.Extensions.AI;
using OpenAI;

namespace Shared;

/// <summary>
/// Connects the lessons to a language model. Any service with an OpenAI-compatible
/// chat API works: Ollama on your own machine, OpenAI, Azure OpenAI, and others.
/// </summary>
public static class ModelClient
{
    public static IChatClient Create()
    {
        // The defaults use Ollama, which is free and needs no account.
        string endpoint = Read("AI_ENDPOINT", "http://localhost:11434/v1");
        string model = Read("AI_MODEL", "llama3.2");
        string apiKey = Read("AI_API_KEY", "not-needed-for-ollama");

        var options = new OpenAIClientOptions { Endpoint = new Uri(endpoint) };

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
