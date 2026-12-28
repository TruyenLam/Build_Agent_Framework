# Sample answer: 05. Model proxy

Lesson: [05.ModelProxy](../../../src/05-Real-Systems/05.ModelProxy/README.md)

## Exercise

Save the number of used tokens in a SQLite file, so that a restart does not set it back to zero.

## Hint

You need one table with the app, the day and the number of tokens. Let the database do the adding, in one command. Why is it risky to read the number, add to it in C#, and write it back?

## Answer

<details>
<summary>Show the answer</summary>

The changes are in [Program.cs](Program.cs) and [Clients.cs](Clients.cs). The rest is the same as in the lesson.

[Clients.cs](Clients.cs) uses a SQLite file, `data/usage.db`.

- `INSERT ... ON CONFLICT ... DO UPDATE` makes a new row or adds to the old one, in **one** command. If you read, add and write in three steps, two requests at the same moment can overwrite each other, and one is lost.
- There is one row for each app and day, so the limit starts again each day, and you can see the use of earlier days.
- `Program.cs` changes in only one place, because everything about counting is in `Clients`.

Run it from the root of the repository:

```
dotnet run --project answers/05-Real-Systems/05.ModelProxy
```

</details>
