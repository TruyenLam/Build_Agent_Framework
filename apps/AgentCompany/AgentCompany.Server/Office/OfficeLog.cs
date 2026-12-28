using AgentCompany.Company;

namespace AgentCompany.Office;

/// <summary>A question from one colleague to another. Parent is the message that made the sender ask.</summary>
internal sealed record OfficeMessage(int Id, int Task, int? Parent, string Sender, string Receiver, string Question, string? Answer, string Tools);

/// <summary>A question of the user, and the final answer of the coordinator.</summary>
internal sealed record OfficeTask(int Id, string Question, string Answer);

/// <summary>Writes down who said what to whom.</summary>
internal sealed class OfficeLog(CompanyDatabase database)
{
    private const string Columns = "id, task, parent, sender, receiver, question, answer, tools";

    public List<OfficeTask> Tasks() => database.Query("SELECT id, question, answer FROM tasks ORDER BY id", row => new OfficeTask(row.GetInt32(0), row.GetString(1), row.GetString(2)));

    public List<OfficeMessage> Messages() => database.Query($"SELECT {Columns} FROM messages ORDER BY id", Read);

    /// <summary>What a department was asked before in the same task, and what it answered.</summary>
    public List<OfficeMessage> AnsweredBy(int task, string receiver) => database.Query(
        $"SELECT {Columns} FROM messages WHERE task = $task AND receiver = $receiver AND answer IS NOT NULL ORDER BY id", Read, ("$task", task), ("$receiver", receiver));

    public OfficeTask StartTask(string question) => database.Query(
        "INSERT INTO tasks (question) VALUES ($question) RETURNING id, question, answer",
        row => new OfficeTask(row.GetInt32(0), row.GetString(1), row.GetString(2)), ("$question", question)).Single();

    public void FinishTask(int task, string answer) => database.Execute("UPDATE tasks SET answer = $answer WHERE id = $id", ("$answer", answer), ("$id", task));

    public OfficeMessage Ask(int task, int? parent, string sender, string receiver, string question) => database.Query(
        $"INSERT INTO messages (task, parent, sender, receiver, question) VALUES ($task, $parent, $sender, $receiver, $question) RETURNING {Columns}",
        Read, ("$task", task), ("$parent", parent), ("$sender", sender), ("$receiver", receiver), ("$question", question)).Single();

    public OfficeMessage Answer(int message, string answer, string tools) => database.Query(
        $"UPDATE messages SET answer = $answer, tools = $tools WHERE id = $id RETURNING {Columns}",
        Read, ("$answer", answer), ("$tools", tools), ("$id", message)).Single();

    private static OfficeMessage Read(Microsoft.Data.Sqlite.SqliteDataReader row) => new(
        row.GetInt32(0), row.GetInt32(1), row.IsDBNull(2) ? null : row.GetInt32(2), row.GetString(3), row.GetString(4),
        row.GetString(5), row.IsDBNull(6) ? null : row.GetString(6), row.GetString(7));
}
