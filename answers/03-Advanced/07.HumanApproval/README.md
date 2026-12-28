# Sample answer: 07. Human approval in a workflow

Lesson: [07.HumanApproval](../../../src/03-Advanced/07.HumanApproval/README.md)

## Exercise

Let the workflow stop without publishing when the person types `cancel`.

## Hint

The person has a third choice now, so the workflow needs a third way out. How can the review say that the person cancelled? Check the conditions of all edges: only one may be true.

## Answer

<details>
<summary>Show the answer</summary>

The complete program is in [Program.cs](Program.cs). The new parts have a comment that starts with "New".

1. `Review` has a new value, `Cancelled`.
2. `CancelStep` is a new step, with its own edge from the person.
3. The other two conditions now also check that the review is not cancelled. Otherwise the word "cancel" would go to the writer as a change.
4. `WithOutputFrom` names both steps that can end the workflow.

You could also just leave the loop in the program. With a step, the workflow itself knows how it ended, and you can do more there, such as inform a colleague.

Run it from the root of the repository:

```
dotnet run --project answers/03-Advanced/07.HumanApproval
```

Look for a line like this one: `Cancelled. Nothing was published.`

</details>
