# 07. Tool approval

Level: Intermediate

## Goal

Make an agent ask for your permission before it does something important.

## New words

- **Approval:** a yes or no from a person before a tool runs.
- **Prompt injection:** a text that tries to give your agent instructions, for example hidden in an email or a web page.

## Run it

In Visual Studio, right-click `07.ToolApproval` in Solution Explorer, choose **Set as Startup Project**, and press **Ctrl+F5**.

Or use the command line, from the root of the repository:

```
dotnet run --project src/02-Intermediate/07.ToolApproval
```

Type `y` to allow the email or `n` to refuse it. No real email is sent. Try both.

Read [Program.cs](Program.cs) next to this page.

## How it works

1. `ApprovalRequiredAIFunction` marks the tool. The framework never runs it without an answer.
2. The model asks for `SendEmail`. The run stops, and the response contains a `ToolApprovalRequestContent`.
3. The program shows the exact values and asks you.
4. `CreateResponse` holds your answer. The next `RunAsync`, with the same session, sends it back.
5. After a yes, the tool runs. After a no, the model reads the reason, which asks it not to try again.

The loop repeats because the agent can still ask again. When we first tested this lesson without a reason, the model asked three times.

Ask for approval when a tool sends, pays, changes or deletes something. Always show the real values, because the model may have chosen the wrong ones. Do not ask for everything, or people will say yes without reading.

Approval also helps against prompt injection. A model cannot reliably tell your instructions from instructions inside a text it reads. For that reason:

- Give an agent only the tools it needs.
- Ask a person before a tool does something you cannot undo.
- Check the values in your own code, as in [05. Middleware](../05.Middleware/README.md).
- Treat what the model writes as text from a stranger. Never run it as code or as a database command.

## Try it yourself

Add a tool that lists the contacts, without approval. Ask the agent to email a contact by name, and see which call needs your permission.

Try it first. If you are stuck, there is a [hint and the sample answer](../../../answers/02-Intermediate/07.ToolApproval/README.md).

## Next

Next lesson: [Intermediate, 08. Background agents](../../02-Intermediate/08.BackgroundAgents/README.md)

To read more: [Tool approval](https://learn.microsoft.com/en-us/agent-framework/agents/tools/tool-approval) and [security](https://learn.microsoft.com/en-us/agent-framework/agents/security)
