# Sample answer: the support assistant behind a web address

Lesson: [01.SupportAssistant](../../../src/04-Capstone/01.SupportAssistant/README.md)

## Exercise

Put the assistant behind a web address, as in [Hosting](../../../src/03-Advanced/03.Hosting/README.md).

## Hint

The chat itself is like the Hosting lesson. The difficult part is the approval. In the console, the program waits for `y` or `n`. A web request cannot wait until an employee has time. So what do you tell the customer, and how does the employee answer?

## Answer

<details>
<summary>Show the answer</summary>

This is one possible design. The complete program is in [Program.cs](Program.cs). It uses the tools, the documents and the memory from [exercises 1 to 3](../01.SupportAssistant/README.md).

| Address | Who | What it does |
|---|---|---|
| `POST /chat` | Customer | Asks a question |
| `GET /approvals` | Employee | Shows what waits for a decision |
| `POST /approvals/{id}` | Employee | Says yes or no, and lets the agent continue |

1. The customer asks for a refund. The agent wants to call `RefundOrder`, which needs approval.
2. The server keeps that request and tells the customer at once that an employee looks at it.
3. The employee decides. Only then does the server continue the conversation, and the tool runs.

- While a request waits, the customer cannot send a new message in that conversation. The server answers 409.
- Each conversation handles one message at a time. Otherwise two answers could overwrite each other.
- If the model service fails after a decision, the request stays, and the employee can decide again. The refund file makes sure that the money goes out only once.

**This server is only for your own computer.** It still needs:

- Sign-in. Here every caller is Anna, and anyone can approve a refund.
- A link between each conversation and its customer, and a limit on the number of requests.
- A store for the conversations and the waiting requests. Here they are in memory and are gone when the server stops.
- A way to tell the customer about the decision. Here only the employee sees that answer, until the customer asks again.

Run it from the root of the repository:

```
dotnet run --project answers/04-Capstone/02.SupportAssistantOnline
```

Then open [chat.http](chat.http) in Visual Studio and send the requests one by one.

</details>
