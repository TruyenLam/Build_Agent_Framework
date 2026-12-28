# Sample answer: 04. Concurrent agents

Lesson: [04.ConcurrentAgents](../../../src/03-Advanced/04.ConcurrentAgents/README.md)

## Exercise

Add an agent that looks at the idea as a competitor would. Does the program become much slower?

## Hint

Add one more agent to the array. To compare the time, use a `Stopwatch`, and run the program a few times with three and with four agents.

## Answer

<details>
<summary>Show the answer</summary>

The complete program is in [Program.cs](Program.cs). The new parts have a comment that starts with "New".

The program does not become much slower. All agents work at the same time, so you wait only for the slowest one. When we ran it with four agents, it took about three seconds.

The cost does grow, because each agent is an extra call to the model. The time also changes from run to run, so one measurement says little.

Run it from the root of the repository:

```
dotnet run --project answers/03-Advanced/04.ConcurrentAgents
```

Look for a line like this one: `4 agents, 3.3 seconds`

</details>
