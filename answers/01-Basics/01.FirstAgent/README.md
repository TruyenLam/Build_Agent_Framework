# Sample answer: 01. First agent

Lesson: [01.FirstAgent](../../../src/01-Basics/01.FirstAgent/README.md)

## Exercise

Change the instructions so that the agent answers like a pirate.

## Hint

You need to change only one text in `Program.cs`. Say who the agent is and how it talks.

## Answer

<details>
<summary>Show the answer</summary>

The complete program is in [Program.cs](Program.cs). The new parts have a comment that starts with "New".

The instructions now describe a pirate. Nothing else changes.

- The instructions go to the model with every question, so both answers sound like a pirate.
- "Answer every question correctly" is there on purpose. Without it, a model may care more about the role than about the facts.

Run it from the root of the repository:

```
dotnet run --project answers/01-Basics/01.FirstAgent
```

Look for a line like this one: `Arr, that be Paris, matey`

</details>
