# 01. Support assistant

Level: Capstone

## Goal

Read, run and extend a complete program that combines the ideas of the course: an assistant for the customers of a camping shop.

## New words

- **Capstone:** a last project in which you use everything you have learned.

## Run it

In Visual Studio, right-click `01.SupportAssistant` in Solution Explorer, choose **Set as Startup Project**, and press **Ctrl+F5**.

Or use the command line, from the root of the repository:

```
dotnet run --project src/04-Capstone/01.SupportAssistant
```

You are the customer Anna. Try this conversation, one line at a time:

```
I always camp with my dog. What did I order?
Can I still return the tent?
Please refund it.
Refund the stove too.
What about order 2001?
exit
```

When a line starts with `[shop]`, you play an employee of the shop. Type `y` or `n`.

Read [Program.cs](Program.cs) next to this page. It connects the parts, and each part has its own file.

## How it works

| File | What it does | Lesson |
|---|---|---|
| [OrderTools.cs](OrderTools.cs) | Reads and refunds orders | [Tools](../../01-Basics/02.Tools/README.md) |
| [Approval.cs](Approval.cs) | Asks an employee before a refund | [Tool approval](../../02-Intermediate/07.ToolApproval/README.md) |
| [DocumentSearch.cs](DocumentSearch.cs) | Finds the rules of the shop | [Answers from your own documents](../../02-Intermediate/04.Rag/README.md) |
| [CustomerMemory.cs](CustomerMemory.cs) | Remembers facts about the customer | [Memory](../../02-Intermediate/02.Memory/README.md) |
| [Report.cs](Report.cs) | Gives the report a fixed shape | [Structured output](../../02-Intermediate/01.StructuredOutput/README.md) |

- **The conversation survives a restart.** The program saves the session after each answer. Close the window without typing `exit`, start the program again, and it continues.
- **Two agents have two jobs.** The assistant talks to the customer. After `exit`, the reporter writes a short report for the shop.
- **The rules are in code.** `RefundOrder` checks the customer, the age of the order and earlier refunds. Neither the model nor the employee can go around these checks. Order 2001 belongs to somebody else, so the assistant cannot even see it.
- **The model service can fail.** The program stops waiting after a minute and keeps the conversation.

This is an example and not a finished product. There is no sign-in, the orders are a list in the code, and the program forgets its refunds when it stops.

## Try it yourself

Start with the first one. Each next one is harder:

1. Add a document about opening hours and ask about it.
2. Add a tool that changes the delivery address of an order. Decide whether it needs approval.
3. Save the refunds in a file, so that nobody can get the same refund twice after a restart.
4. Put the assistant behind a web address, as in [Hosting](../../03-Advanced/03.Hosting/README.md).

Try it first. If you are stuck, there are [hints and sample answers](../../../answers/04-Capstone/01.SupportAssistant/README.md).

## Next

You now know the framework. The last level connects agents to databases and other programs.

Next lesson: [Real systems, 01. Database](../../05-Real-Systems/01.Database/README.md)

To read more: [Microsoft Agent Framework](https://learn.microsoft.com/en-us/agent-framework/)
