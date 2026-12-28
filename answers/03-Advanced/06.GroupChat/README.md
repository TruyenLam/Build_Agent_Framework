# Sample answer: 06. Group chat

Lesson: [06.GroupChat](../../../src/03-Advanced/06.GroupChat/README.md)

## Exercise

Make the critic stricter, for example with at most ten words. How many turns do the agents need now?

## Hint

Change the limit in the instructions of the critic. Then count the messages, or let the program count them.

## Answer

<details>
<summary>Show the answer</summary>

The complete program is in [Program.cs](Program.cs). The new parts have a comment that starts with "New".

The number changes from run to run. When we ran the lesson with 20 words, it took two or four turns. With 10 words, it took four turns both times.

- A stricter critic often needs more turns, and every turn costs time and money.
- The program also prints how the chat ended. If it stopped at the maximum, nobody approved the text.
- Models are not good at counting words, so the critic may approve a text that is too long. A limit like this is safer in code, for example in `ShouldTerminateAsync`.

Run it from the root of the repository:

```
dotnet run --project answers/03-Advanced/06.GroupChat
```

Look for a line like this one: `4 turns, approved`

</details>
