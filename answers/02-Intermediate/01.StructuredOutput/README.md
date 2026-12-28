# Sample answer: 01. Structured output

Lesson: [01.StructuredOutput](../../../src/02-Intermediate/01.StructuredOutput/README.md)

## Exercise

Use a text that does not mention the cooking time. What does the model put in `Minutes`?

## Hint

First, only change the text and run the lesson. Is the value in `Minutes` true? Then think about which C# type can say "I do not know".

## Answer

<details>
<summary>Show the answer</summary>

The complete program is in [Program.cs](Program.cs). The new parts have a comment that starts with "New".

With the original `int Minutes`, the model must write some number. When we ran it, it wrote `0`. Another model may guess a normal cooking time. Both look like real data to the rest of your program.

The answer makes two changes:

- `int?` allows an empty value, so the model has a way to say that the text does not mention it.
- The description says when to use `null`, and tells the model not to guess.

Do this for every value that may be missing in the text.

Run it from the root of the repository:

```
dotnet run --project answers/02-Intermediate/01.StructuredOutput
```

Look for a line like this one: `Minutes:     not in the text`

</details>
