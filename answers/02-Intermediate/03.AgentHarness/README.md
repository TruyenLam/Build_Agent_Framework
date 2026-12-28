# Sample answer: 03. Agent harness

Lesson: [03.AgentHarness](../../../src/02-Intermediate/03.AgentHarness/README.md)

## Exercise

Plan something of your own, such as a weekend trip. Then let the person type a change to the plan, and send it to the agent before you switch to execute mode.

## Hint

The agent changes its plan when you send it another message in the same session. Which mode must it be in at that moment? Use a loop, so that the person can change the plan more than once.

## Answer

<details>
<summary>Show the answer</summary>

The complete program is in [Program.cs](Program.cs). The new parts have a comment that starts with "New".

- The loop reads a line. Enter accepts the plan, `stop` ends the program, and any other text goes to the agent as a change.
- `SetModeAsync` comes **after** the loop. Until then the agent is in plan mode, so it changes the to-do list and does not start the work.
- The session is the same each time, so the agent knows the plan that you want to change.

Run it from the root of the repository:

```
dotnet run --project answers/02-Intermediate/03.AgentHarness
```

Look for a line like this one: `--- New plan ---`

</details>
