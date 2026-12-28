# Setup

## Default: a free model on your own computer

1. Install [Visual Studio 2026](https://visualstudio.microsoft.com/) with the **.NET desktop development** workload. The lessons need .NET 10.
2. Install [Ollama](https://ollama.com/download) and start it. It needs no account, and your questions stay on your computer.
3. In a terminal, download a model. It is about 2 GB:

   ```
   ollama pull llama3.2
   ```

4. Open `AgentFrameworkLearning.slnx` in Visual Studio.
5. In Solution Explorer, right-click `01.TalkToAModel` and choose **Set as Startup Project**.
6. Press **Ctrl+F5** to run it, or **F5** to run it with the debugger.

Tip: to always run the lesson you have selected, right-click the solution, choose **Configure Startup Projects**, and select **Current selection**.

This is a small model. It sometimes ignores a tool or gives a wrong answer. If that happens, run the lesson again or try a larger model.

## Without Visual Studio

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download) and Ollama, download the model as above, and run a lesson from the root of the repository:

```
dotnet run --project src/00-Start-Here/01.TalkToAModel
```

## Use another service

The lessons work with any service that has an OpenAI-compatible chat API. Three environment variables choose the service:

| Variable | Meaning | Default |
|---|---|---|
| `AI_ENDPOINT` | Address of the service | `http://localhost:11434/v1` |
| `AI_MODEL` | Name of the model | `llama3.2` |
| `AI_API_KEY` | Your API key | Not needed for Ollama |

On Windows, set them for your user account in a terminal. This example is for OpenAI:

```
setx AI_ENDPOINT "https://api.openai.com/v1"
setx AI_MODEL "<a chat model your account can use>"
setx AI_API_KEY "<your API key>"
```

Then restart Visual Studio, because it reads these values when it starts. To go back to Ollama, delete the three variables in **Edit environment variables for your account** and restart Visual Studio again.

On macOS or Linux, use `export AI_ENDPOINT="..."` and so on in the terminal where you run the lessons.

For Azure OpenAI, set `AI_ENDPOINT` to `https://<your-resource>.openai.azure.com/openai/v1/` and `AI_MODEL` to the name of your deployment.

Paid services charge for each request. Never write an API key in a source file or commit it to Git.

## If something goes wrong

- **Visual Studio cannot find .NET 10:** open Visual Studio Installer and update Visual Studio.
- **Connection refused:** Ollama is not running. Start it and try again.
- **Model not found:** run `ollama pull` with the name in `AI_MODEL`.
- **401 or 403:** the API key is missing or wrong, or it belongs to a different service.
