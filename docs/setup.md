# Setup

By default, the lessons use the model [`deepseek/deepseek-v4.1-flash-1214`](https://openrouter.ai/deepseek/deepseek-v4.1-flash-1214) through OpenRouter. You can also use [Ollama for free](#use-ollama-for-free) or [another service](#use-another-service).

## 1. Create an API key

1. Create an account at [openrouter.ai](https://openrouter.ai/) and add a small amount of credit. OpenRouter charges for each request. The model page shows the current price.
2. Create a key on the [API keys page](https://openrouter.ai/keys). Give it a low credit limit, so that a mistake cannot cost much.
3. Copy the key. Treat it like a password.

## 2. Save the key on your computer

Save the key in an environment variable, outside the code, so that it can never end up on GitHub.

1. In the Windows Start menu, search for **Edit environment variables for your account** and open it.
2. Under **User variables**, choose **New**.
3. Enter `AI_API_KEY` as the name and your key as the value, then choose **OK**.
4. Close Visual Studio and open it again. It reads environment variables only when it starts.

On macOS or Linux, run `export AI_API_KEY="<your API key>"` in the terminal where you run the lessons.

Never write the key in a source file, in `launchSettings.json`, or in a chat or issue. If other people may have seen it, delete it on OpenRouter and create a new one.

The text you send goes to OpenRouter and to the company that runs the model, so do not send private or secret information.

## 3. Run the first lesson

1. Install [Visual Studio 2026](https://visualstudio.microsoft.com/) with the **.NET desktop development** workload. The lessons need .NET 10.
2. Open `AgentFrameworkLearning.slnx`.
3. In Solution Explorer, right-click `01.TalkToAModel` and choose **Set as Startup Project**.
4. Press **Ctrl+F5** to run it, or **F5** to run it with the debugger.

Tip: to always run the lesson you have selected, right-click the solution, choose **Configure Startup Projects**, and select **Current selection**.

## Without Visual Studio

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download), save the key as above, and run a lesson from the root of the repository:

```
dotnet run --project src/00-Start-Here/01.TalkToAModel
```

## Use Ollama for free

[Ollama](https://ollama.com/download) runs a model on your own computer. It needs no account and no key, and your questions stay on your computer.

1. Install Ollama and start it.
2. In a terminal, download a model. It is about 2 GB:

   ```
   ollama pull llama3.2
   ```

3. Add two environment variables, in the same way as above, and restart Visual Studio:

   | Variable | Value |
   |---|---|
   | `AI_ENDPOINT` | `http://localhost:11434/v1` |
   | `AI_MODEL` | `llama3.2` |

This is a small model. It sometimes ignores a tool or gives a wrong answer.

## Use another service

The lessons work with any service that has an OpenAI-compatible chat API. Three environment variables choose the service:

| Variable | Meaning | Default |
|---|---|---|
| `AI_ENDPOINT` | Address of the service | `https://openrouter.ai/api/v1` |
| `AI_MODEL` | Name of the model | `deepseek/deepseek-v4.1-flash-1214` |
| `AI_API_KEY` | Your API key | None |

- **OpenAI:** set `AI_ENDPOINT` to `https://api.openai.com/v1` and `AI_MODEL` to a chat model your account can use.
- **Azure OpenAI:** set `AI_ENDPOINT` to `https://<your-resource>.openai.azure.com/openai/v1/` and `AI_MODEL` to the name of your deployment.

The key must belong to the service in `AI_ENDPOINT`. The lessons use tools and structured output, so choose a model that supports both.

## If something goes wrong

- **"Set the AI_API_KEY environment variable":** the program cannot see your key. Check the name of the variable, then restart Visual Studio.
- **401:** the key is wrong, or it belongs to a different service.
- **402:** your OpenRouter account or key has no credit left.
- **429:** too many requests. Wait a moment and try again.
- **The structured output lesson fails with a JSON error:** OpenRouter can send a request to different companies, and not all of them support structured output. Run the lesson again.
- **Visual Studio cannot find .NET 10:** open Visual Studio Installer and update Visual Studio.
- **Connection refused, with Ollama:** Ollama is not running. Start it and try again.
