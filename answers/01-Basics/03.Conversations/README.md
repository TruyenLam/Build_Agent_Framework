# Sample answer: 03. Conversations

Lesson: [03.Conversations](../../../src/01-Basics/03.Conversations/README.md)

## Exercise

Make a loop that reads questions with `Console.ReadLine()` until you type `exit`. You now have your own chat program.

## Hint

Use `while (true)` and leave the loop with `break`. Think about where you create the session: before the loop, or inside it?

## Answer

<details>
<summary>Show the answer</summary>

The complete program is in [Program.cs](Program.cs). - The session is created **once, before the loop**. If you create it inside the loop, the agent forgets everything after each question.
- `ReadLine` returns `null` when the input is closed, so the loop also stops then. Without that check, the program could run forever.
- An empty line is skipped, so it does not cost a call to the model.

To go further, print the answer piece by piece with `RunStreamingAsync`, as in [First agent](../../../src/01-Basics/01.FirstAgent/README.md).

Run it from the root of the repository:

```
dotnet run --project answers/01-Basics/03.Conversations
```

Tell it your name, and then ask for it. Type `exit` to stop.

</details>
