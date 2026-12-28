# Sample answer: 02. Sequential agents

Lesson: [02.SequentialAgents](../../../src/03-Advanced/02.SequentialAgents/README.md)

## Exercise

Add a third agent that translates the slogan into your own language.

## Hint

Make the agent and add it to the list. The order in the list is the order of the work.

## Answer

<details>
<summary>Show the answer</summary>

The complete program is in [Program.cs](Program.cs). The new parts have a comment that starts with "New".

- The translator is the last one in the list, so it translates the improved slogan.
- It sees the whole conversation, with two slogans. That is why the instructions say "the last slogan" and "the translation only".
- `Console.OutputEncoding` lets the console show the letters of other languages.

Change "Spanish" to your own language.

Run it from the root of the repository:

```
dotnet run --project answers/03-Advanced/02.SequentialAgents
```

Look for a line like this one: `[Translator]`

</details>
