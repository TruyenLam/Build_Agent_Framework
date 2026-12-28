# Sample answer: 01. First workflow

Lesson: [01.FirstWorkflow](../../../src/03-Advanced/01.FirstWorkflow/README.md)

## Exercise

Add a third step that puts three exclamation marks after the text.

## Hint

Make the step in the same way as `uppercase`. Then connect it with an edge. Which step gives the result of the workflow now?

## Answer

<details>
<summary>Show the answer</summary>

The complete program is in [Program.cs](Program.cs). The new parts have a comment that starts with "New".

1. `addMarks` is a function, and `BindAsExecutor` makes it a step.
2. A second edge goes from `reverse` to `exclaim`.
3. `WithOutputFrom` now names the last step.

The marks come after the reversed text because the step runs last. If you put it before `reverse`, the marks end up at the front.

Run it from the root of the repository:

```
dotnet run --project answers/03-Advanced/01.FirstWorkflow
```

Look for a line like this one: `Exclaim: !DLROW ,OLLEH!!!`

</details>
