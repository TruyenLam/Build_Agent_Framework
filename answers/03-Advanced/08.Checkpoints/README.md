# Sample answer: 08. Checkpoints

Lesson: [08.Checkpoints](../../../src/03-Advanced/08.Checkpoints/README.md)

## Exercise

Make the `Pay` step fail instead of `Ship`. Which steps does the second run repeat?

## Hint

Move `powerFails` to the other step. Before you run it, write down which steps you expect in the second run.

## Answer

<details>
<summary>Show the answer</summary>

The complete program is in [Program.cs](Program.cs). The new parts have a comment that starts with "New".

The second run does `Pay` and `Ship`. It does not repeat `Pack`, because a checkpoint was saved after that step.

`Pay` starts again from its beginning. In this lesson it fails before it does anything. A real payment could fail **after** the money is gone but before the checkpoint. So a real step first asks the payment service whether this order is already paid.

Run it from the root of the repository:

```
dotnet run --project answers/03-Advanced/08.Checkpoints
```

Look for a line like this one: `Continue from the last checkpoint.`

</details>
