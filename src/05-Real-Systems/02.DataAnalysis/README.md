# 02. Data analysis

Level: Real systems

## Goal

Let an agent search through a large table, step by step, until it finds the reason for a change.

## New words

- **DuckDB:** a database for analysis. Like SQLite, it runs inside your program and needs no server.
- **CSV:** a text file with one row on each line and commas between the values.
- **Column store:** a database that keeps the values of each column together. That makes sums over many rows fast.

## Run it

In Visual Studio, right-click `02.DataAnalysis` in Solution Explorer, choose **Set as Startup Project**, and press **Ctrl+F5**.

Or use the command line, from the root of the repository:

```
dotnet run --project src/05-Real-Systems/02.DataAnalysis
```

The program writes a CSV file with about 120,000 made-up sales. DuckDB imports it, and then the agent starts to work.

Read [Program.cs](Program.cs), [SalesData.cs](SalesData.cs) and [SalesFile.cs](SalesFile.cs) next to this page. Look at `SalesFile.cs` last, because it contains the answer to the question.

## How it works

- **Which database?** SQLite is made for many small reads and changes, such as orders in a shop. DuckDB is made for questions about many rows at once, such as revenue for each month. Programs often use both.
- **Importing** is one line: `CREATE TABLE sales AS SELECT * FROM read_csv(...)`. DuckDB finds the names and types of the columns.
- **`SUMMARIZE`** gives the smallest and largest value of each column. The agent gets this summary in its instructions, so it does not have to guess.
- **Several steps:** the instructions tell the agent to start with the big picture and then compare the parts. Each `[sql]` line is one step. Follow them, and you see how it finds the cause.
- **C# does the counting.** The database adds up the numbers, and the model only decides what to ask. Never let a model add up long lists itself.

The limits are like those in the previous lesson. DuckDB needs one more, because its queries can also read files and web addresses:

```
SET enable_external_access = false;
SET lock_configuration = true;
```

The second line comes last. After it, no query can change the settings.

The data shows **where** and **when** the revenue fell. It does not show **why**. A good analyst says so, and the instructions ask for that. These limits protect against mistakes. If strangers can use your agent, also run it in a separate environment, such as a container.

## Try it yourself

Add a second file with the rain for each day and city, and import it into a second table. Then ask whether people buy less in the stores on rainy days.

Try it first. If you are stuck, there is a [hint and the sample answer](../../../answers/05-Real-Systems/02.DataAnalysis/README.md).

## Next

Next lesson: [Real systems, 03. MCP server](../../05-Real-Systems/03.McpServer/README.md)

To read more: [Securing DuckDB](https://duckdb.org/docs/current/operations_manual/securing_duckdb/overview.html) and [DuckDB.NET](https://duckdb.net/)
