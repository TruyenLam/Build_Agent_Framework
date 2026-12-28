# Sample answer: 08. Background agents

Lesson: [08.BackgroundAgents](../../../src/02-Intermediate/08.BackgroundAgents/README.md)

## Exercise

Add a third expert that knows the public transport of a city.

## Hint

Make a third agent like the other two, with a clear description. Where does the main agent learn that it exists? How long may its answer be now?

## Answer

<details>
<summary>Show the answer</summary>

The complete program is in [Program.cs](Program.cs). The new parts have a comment that starts with "New".

- `TransportExpert` has its own instructions, and a description that does not overlap with the others.
- It is in the list of the `BackgroundAgentsProvider`. The main agent finds it there.
- The final answer may now have three sentences, one for each expert.

The program does not become much slower, because the experts work at the same time. It does cost more, because each expert is an extra call to the model.

Run it from the root of the repository:

```
dotnet run --project answers/02-Intermediate/08.BackgroundAgents
```

Look for a line like this one: `[guide] background_agents_start_task: TransportExpert`

</details>
