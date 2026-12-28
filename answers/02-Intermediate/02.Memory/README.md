# Sample answer: 02. Memory

Lesson: [02.Memory](../../../src/02-Intermediate/02.Memory/README.md)

## Exercise

Add a second tool, `Forget`, that removes a fact. Then tell the agent that you eat meat again.

## Hint

`Forget` is almost the opposite of `Remember`: load the facts, remove one, and save the file. The agent must also know when to use it. What should the tool answer when the fact is not in the list?

## Answer

<details>
<summary>Show the answer</summary>

The complete program is in [Program.cs](Program.cs). The new parts have a comment that starts with "New".

1. `Forget` removes the fact and saves the file. It is in the `Tools` list, next to `Remember`.
2. The instructions say when to use it: when a saved fact is no longer true.
3. If no fact matches, the tool sends back the saved facts. The model can then try again with the exact text.

The agent may also save a new fact, such as "The user eats meat". That is fine.

Run it from the root of the repository:

```
dotnet run --project answers/02-Intermediate/02.Memory
```

Look for a line like this one: `[memory] Removed: The user is a vegetarian.`

</details>
