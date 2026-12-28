# Sample answer: 07. Tool approval

Lesson: [07.ToolApproval](../../../src/02-Intermediate/07.ToolApproval/README.md)

## Exercise

Add a tool that lists the contacts, without approval. Ask the agent to email a contact by name, and see which call needs your permission.

## Hint

Add the new tool to the list without the wrapper `ApprovalRequiredAIFunction`. The rest of the program can stay the same.

## Answer

<details>
<summary>Show the answer</summary>

The complete program is in [Program.cs](Program.cs). The new parts have a comment that starts with "New".

- `ListContacts` only reads, so it runs at once. `SendEmail` still needs your permission.
- The model first lists the contacts, finds the address of Lena, and then asks to send the email.
- You see the real address in the question before you say yes. That matters, because the model chose it.

Reading is not always harmless. If a tool shows private data, think about who can read the answer.

Run it from the root of the repository:

```
dotnet run --project answers/02-Intermediate/07.ToolApproval
```

Look for a line like this one: `[tool] ListContacts()`

</details>
