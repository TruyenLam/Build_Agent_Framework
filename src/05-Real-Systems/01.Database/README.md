# 01. Database

Level: Real systems

## Goal

Let an agent answer questions from a SQLite database, without any risk for the data.

## New words

- **SQLite:** a database in one file. It needs no server and no installation.
- **SQL:** the language of databases. A `SELECT` query reads data.
- **Read-only:** able to read, but not to change anything.

## Run it

In Visual Studio, right-click `01.Database` in Solution Explorer, choose **Set as Startup Project**, and press **Ctrl+F5**.

Or use the command line, from the root of the repository:

```
dotnet run --project src/05-Real-Systems/01.Database
```

The program makes a small shop database, `shop.db`, next to the program. All people and numbers in it are made up.

Read [Program.cs](Program.cs), [SafeDatabase.cs](SafeDatabase.cs) and [ShopDatabase.cs](ShopDatabase.cs) next to this page.

## How it works

1. The instructions contain the tables, so the model knows which data exists.
2. The model writes a query and calls `RunQuery`. The line that starts with `[sql]` shows the query.
3. Your program runs the query and sends the rows back. The model uses them in its answer.
4. If a query fails, the model gets the error message. It can often repair its own query.

**The model writes code that runs on your data.** It can make a mistake, and a user can ask it to do harm. A sentence such as "never delete anything" in the instructions is not enough. So the limits are in [SafeDatabase.cs](SafeDatabase.cs):

| Limit | How |
|---|---|
| No changes | SQLite opens the file as read-only |
| Only `SELECT`, and no email addresses | The authorizer: SQLite asks our method about each part of a query |
| No endless queries | SQLite stops a query after two seconds |
| No long results | At most 50 rows |

The last two questions in the program show the limits at work. Two locks stop the `DELETE`, so one mistake in our code does not open the door.

Everything the agent reads goes to the model service. Block private columns, or leave them out of the database that the agent uses. In SQL Server or PostgreSQL, give the agent its own user that may only read certain views.

Check important numbers yourself. A query can run without an error and still answer a slightly different question.

## Try it yourself

Replace `RunQuery` with a tool that has one fixed query, such as the sales in a period and a city. Which questions can the agent no longer answer? What do you win?

Try it first. If you are stuck, there is a [hint and the sample answer](../../../answers/05-Real-Systems/01.Database/README.md).

## Next

Next lesson: [Real systems, 02. Data analysis](../../05-Real-Systems/02.DataAnalysis/README.md)

To read more: [Microsoft.Data.Sqlite](https://learn.microsoft.com/en-us/dotnet/standard/data/sqlite/) and the [authorizer of SQLite](https://www.sqlite.org/c3ref/set_authorizer.html)
