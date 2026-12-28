# Sample answer: 02. Data analysis

Lesson: [02.DataAnalysis](../../../src/05-Real-Systems/02.DataAnalysis/README.md)

## Exercise

Add a second file with the rain for each day and city, and import it into a second table. Then ask whether people buy less in the stores on rainy days.

## Hint

Add the new file to `Import` in the same way as the first one. The agent must also know about the second table, so look at `Describe`. Which two columns connect the tables?

## Answer

<details>
<summary>Show the answer</summary>

The changes are in [Program.cs](Program.cs), [SalesData.cs](SalesData.cs) and [WeatherFile.cs](WeatherFile.cs). The rest is the same as in the lesson.

- [WeatherFile.cs](WeatherFile.cs) writes the second file, and `Import` makes the table `weather`.
- `Describe` now shows both tables, and says which columns belong together.
- The agent joins the tables on the day **and** the city. With only the day, each sale would count four times, once for each city.

**What should it find?** The rain in this file is random and has no effect on the sales. When we ran it, the agent still reported that the stores sell 3% less on rainy days. That is only chance. Small differences appear in all data, so ask how large a difference must be before it means something. An agent rarely does this by itself. Try to add it to the instructions.

Run it from the root of the repository:

```
dotnet run --project answers/05-Real-Systems/02.DataAnalysis
```

</details>
