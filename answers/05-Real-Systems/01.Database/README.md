# Sample answer: 01. Database

Lesson: [01.Database](../../../src/05-Real-Systems/01.Database/README.md)

## Exercise

Replace `RunQuery` with a tool that has one fixed query, such as the sales in a period and a city. Which questions can the agent no longer answer? What do you win?

## Hint

In the query, use parameters such as `$city` for the values. How can the tool say "all cities"?

## Answer

<details>
<summary>Show the answer</summary>

The changes are in [Program.cs](Program.cs) and [SalesQueries.cs](SalesQueries.cs). The rest is the same as in the lesson.

[SalesQueries.cs](SalesQueries.cs) has one query. The model chooses only the two dates and the city.

| | Free SQL | Fixed query |
|---|---|---|
| Questions | Almost all | Only what you planned |
| Risk | You need several limits | Small |
| Numbers | The model can write a wrong query | You have tested the query |

- The agent cannot say which products are out of stock. It should say so, and not guess.
- Always give values as **parameters**. The test sends the city `x' OR '1'='1`. As a parameter, that is just a strange name of a city. As a part of the text, it would change the query.

Start with fixed queries for the questions that people ask often. Use free SQL only for people who may see all the data anyway.

Run it from the root of the repository:

```
dotnet run --project answers/05-Real-Systems/01.Database
```

</details>
