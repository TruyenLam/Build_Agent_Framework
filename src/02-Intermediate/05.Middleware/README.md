# 05. Middleware

Level: Intermediate

## Goal

Add your own checks around an agent: hide private data from the model, and block a tool call that is not allowed.

## New words

- **Middleware:** code that runs before and after a step, and can change or stop it. ASP.NET Core uses the same idea for web requests.

## Run it

In Visual Studio, right-click `05.Middleware` in Solution Explorer, choose **Set as Startup Project**, and press **Ctrl+F5**.

Or use the command line, from the root of the repository:

```
dotnet run --project src/02-Intermediate/05.Middleware
```

Read [Program.cs](Program.cs) next to this page.

## How it works

```
question -> HideEmailAddresses -> agent -> model
                                    |
                                    +-> CheckToolCall -> CancelOrder
```

- `AsBuilder()` lets you put layers around an agent, and `Build()` returns the new agent.
- `HideEmailAddresses` runs around each question. It replaces the email address, and then calls the inner agent.
- `CheckToolCall` runs around each tool call. For order 1001 it calls `next`, which runs the tool. For any other order it returns its own text, so the tool never runs. The model reads that text and tells the customer.

Rules in the instructions are only a request, and a model can ignore them. Rules in middleware are normal code, so they always apply. Put important rules in code.

The pattern for email addresses is simple and misses some of them. It is an example, not complete protection of private data. It also covers only `RunAsync`. A program that uses `RunStreamingAsync` should have its own `runStreamingFunc`.

## Try it yourself

Add middleware that measures how long each question takes and prints the time.

Try it first. If you are stuck, there is a [hint and the sample answer](../../../answers/02-Intermediate/05.Middleware/README.md).

## Next

Next lesson: [Intermediate, 06. Agent Skills](../../02-Intermediate/06.AgentSkills/README.md)

To read more: [Middleware](https://learn.microsoft.com/en-us/agent-framework/concepts/agents/middleware/)
