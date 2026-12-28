using System.Diagnostics;
using DataAnalysis;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Shared;

string folder = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "data")).FullName;
string csv = Path.Combine(folder, "sales.csv");
string weather = Path.Combine(folder, "weather.csv");
string file = Path.Combine(folder, "sales.duckdb");

// Two years of made-up sales. DuckDB reads the CSV file itself and finds the names and types of the columns.
int rows = SalesFile.Create(csv);
WeatherFile.Create(weather); // New
var clock = Stopwatch.StartNew();
SalesData.Import(csv, weather, file);
Console.WriteLine($"DuckDB imported {rows:N0} sales in {clock.Elapsed.TotalSeconds:F1} seconds.");

using var sales = new SalesData(file);

AIAgent analyst = ModelClient.Create().AsAIAgent(
    instructions: $"""
        You are a data analyst for a camping shop. The data ends on 30 November 2026.
        Use the RunQuery tool to read a DuckDB database. Work step by step: start with the big picture,
        then compare the parts until you find where a change comes from. Use at most eight queries.
        Name only facts that the data shows. The data can show where and when something changed, but not always why.
        Finish with a report of at most five short sentences, with the most important numbers.

        The tables:
        {sales.Describe()}
        """,
    name: "DataAnalyst",
    tools: [AIFunctionFactory.Create(sales.RunQuery, name: nameof(sales.RunQuery))]);

const string Question = "Do we sell less in our stores on rainy days than on dry days? Compare with online sales.";
Console.WriteLine($"You: {Question}");
Console.WriteLine($"Agent: {await analyst.RunAsync(Question)}");
