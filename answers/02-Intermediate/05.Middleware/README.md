# Sample answer: 05. Middleware

Lesson: [05.Middleware](../../../src/02-Intermediate/05.Middleware/README.md)

## Exercise

Add middleware that measures how long each question takes and prints the time.

## Hint

Start from `HideEmailAddresses`. It already runs around each question. Use a `Stopwatch`, and note that you must wait for the answer before you read the time.

## Answer

<details>
<summary>Show the answer</summary>

The complete program is in [Program.cs](Program.cs). The new parts have a comment that starts with "New".

- `MeasureTime` starts a clock, waits for the inner agent, and prints the time.
- It must use `await`. `HideEmailAddresses` returns the task without waiting, which would stop the clock too early here.
- `finally` prints the time even if the agent fails.
- It is the first `Use`, so it is the outer layer. The time includes the other middleware, the tools and all calls to the model.

Run it from the root of the repository:

```
dotnet run --project answers/02-Intermediate/05.Middleware
```

Look for a line like this one: `[time] 2.2 seconds`

</details>
