# 01. Talk to a model

Level: Start here

## Goal

Send a question to an AI language model and print its answer.

## New words

- **Language model:** a program that has learned from a huge amount of text. It writes an answer one small piece at a time, by choosing what is likely to come next.
- **Prompt:** the text you send to the model.

## Run it

In Visual Studio, right-click `01.TalkToAModel` in Solution Explorer, choose **Set as Startup Project**, and press **Ctrl+F5**.

Or use the command line, from the root of the repository:

```
dotnet run --project src/00-Start-Here/01.TalkToAModel
```

Read [Program.cs](Program.cs) next to this page.

## How it works

- `ModelClient.Create()` returns an `IChatClient`, the standard .NET interface for chat models. The helper is in `src/Shared`. It uses the OpenAI client, because OpenRouter, Ollama and many other services offer the same API.
- `GetResponseAsync` sends your prompt and returns the answer.

Three things to remember about language models:

- **The answer changes.** Ask the same question twice and you may get different words, so do not compare answers with `==` in tests.
- **The model remembers nothing.** Each call starts from zero, unless you send the earlier messages again.
- **The answer can be wrong.** A model writes text that sounds right, even when it is not. Check anything important.

## Try it yourself

Run the program three times and compare the answers. Then ask a question about something you know very well. Is the answer correct?

Try it first. If you are stuck, there is a [hint and the sample answer](../../../answers/00-Start-Here/01.TalkToAModel/README.md).

## Next

Next lesson: [Basics, 01. First agent](../../01-Basics/01.FirstAgent/README.md)

To read more: [Microsoft.Extensions.AI](https://learn.microsoft.com/en-us/dotnet/ai/microsoft-extensions-ai)
