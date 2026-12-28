# Sample answer: 05. Handoff

Lesson: [05.Handoff](../../../src/03-Advanced/05.Handoff/README.md)

## Exercise

Add a colleague who knows about parking. Then ask something that nobody can answer, and see what happens.

## Hint

Make the agent and add it to `WithHandoffs`. For the second part, first run it without other changes. Then read the instructions of the receptionist: do they say what to do when nobody fits?

## Answer

<details>
<summary>Show the answer</summary>

The complete program is in [Program.cs](Program.cs). The new parts have a comment that starts with "New".

**Parking:** a new agent with a clear description, added to the list in `WithHandoffs`.

**A question that nobody can answer:** the original instructions say "Always hand the guest over" and "Never answer yourself". They do not say what to do when nobody fits, so the model decides. When we ran it, the receptionist said that nobody could help with a football match. But without the parking colleague, it sent a question about parking to housekeeping, who could not help.

The answer adds one sentence to the instructions, so the receptionist now has a way out: say sorry, and do not hand over.

Run it from the root of the repository:

```
dotnet run --project answers/03-Advanced/05.Handoff
```

Look for a line like this one: `[Reception] I’m sorry, but the hotel cannot answer questions about football match results.`

</details>
