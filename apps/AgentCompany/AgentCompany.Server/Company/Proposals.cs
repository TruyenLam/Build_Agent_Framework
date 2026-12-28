using System.Globalization;

namespace AgentCompany.Company;

/// <summary>Something that a department wants to do. Nothing happens until a person says yes.</summary>
internal sealed record Proposal(
    int Id, int Task, string Department, string Kind, string Description, string Item, int Quantity,
    string? Partner, double? Price, string? Date, string Status, string? Result);

/// <summary>Saves proposals, and carries them out after a yes. The agents cannot call Decide.</summary>
internal sealed class Proposals(CompanyDatabase database)
{
    public const string Purchase = "purchase";
    public const string Production = "production";
    public const string Sale = "sale";

    private const string Columns = "id, task, department, kind, description, item, quantity, partner, price, date, status, result";

    private readonly Lock _lock = new();

    public List<Proposal> List() => database.Query($"SELECT {Columns} FROM proposals ORDER BY id", Read);

    /// <summary>Finds an open proposal for the same thing, so that nothing is bought or built twice.</summary>
    public Proposal? FindWaiting(string kind, string item) => List().Find(proposal =>
        proposal.Kind == kind && proposal.Item == item && proposal.Status == "waiting");

    public Proposal Add(int task, string department, string kind, string description, string item, int quantity, string? partner = null, double? price = null, string? date = null) =>
        database.Query(
            $"""
            INSERT INTO proposals (task, department, kind, description, item, quantity, partner, price, date)
            VALUES ($task, $department, $kind, $description, $item, $quantity, $partner, $price, $date) RETURNING {Columns}
            """,
            Read,
            ("$task", task), ("$department", department), ("$kind", kind), ("$description", description), ("$item", item),
            ("$quantity", quantity), ("$partner", partner), ("$price", price), ("$date", date)).Single();

    /// <summary>Returns null if there is no such proposal, or if somebody has already decided.</summary>
    public Proposal? Decide(int id, bool approved)
    {
        // One decision at a time, so that two purchases cannot spend the same money.
        lock (_lock)
        {
            if (Find(id) is not { Status: "waiting" } proposal)
            {
                return null;
            }

            // The world can change between the proposal and the yes, so the check happens now.
            string? problem = approved ? FindProblem(proposal) : null;
            if (approved && problem is null)
            {
                CarryOut(proposal);
            }

            // If it is not possible yet, it keeps waiting, so the owner can say yes again later.
            string status = !approved ? "rejected" : problem is null ? "done" : "waiting";
            database.Execute("UPDATE proposals SET status = $status, result = $result WHERE id = $id", ("$status", status), ("$result", problem), ("$id", id));
            return Find(id);
        }
    }

    private Proposal? Find(int id) => database.Query($"SELECT {Columns} FROM proposals WHERE id = $id", Read, ("$id", id)).SingleOrDefault();

    private string? FindProblem(Proposal proposal) => proposal.Kind switch
    {
        Purchase when Number("SELECT balance FROM cash") < proposal.Quantity * proposal.Price => "There is not enough money in the bank.",
        Production when Number(
            """
            SELECT count(*) FROM recipes JOIN parts ON parts.name = part
            WHERE product = $item AND recipes.quantity * $quantity >
                stock - reserved + (SELECT coalesce(sum(deliveries.quantity), 0) FROM deliveries WHERE deliveries.part = parts.name)
            """, ("$item", proposal.Item), ("$quantity", proposal.Quantity)) > 0 => "Some parts are missing. Buy them first.",
        Production when FreeHours(proposal) < HoursFor(proposal) => "There are not enough free hours from this week on.",
        _ => null,
    };

    private void CarryOut(Proposal proposal)
    {
        switch (proposal.Kind)
        {
            case Purchase:
                database.Execute(
                    """
                    UPDATE cash SET balance = balance - $quantity * $price;
                    INSERT INTO deliveries VALUES ($item, $quantity, $partner, $date);
                    """,
                    ("$quantity", proposal.Quantity), ("$price", proposal.Price), ("$item", proposal.Item), ("$partner", proposal.Partner), ("$date", proposal.Date));
                break;

            case Production:
                // Fill the free hours week by week, starting with the week of the proposal.
                database.Execute(
                    """
                    UPDATE parts SET reserved = reserved + $quantity * (SELECT quantity FROM recipes WHERE product = $item AND part = parts.name)
                    WHERE name IN (SELECT part FROM recipes WHERE product = $item);
                    WITH plan AS MATERIALIZED (
                        SELECT monday, hours - booked AS free, sum(hours - booked) OVER (ORDER BY monday) - (hours - booked) AS free_before
                        FROM weeks WHERE monday >= $date)
                    UPDATE weeks SET booked = booked + max(0, min(free, $needed - free_before)) FROM plan WHERE plan.monday = weeks.monday;
                    """,
                    ("$quantity", proposal.Quantity), ("$item", proposal.Item), ("$needed", HoursFor(proposal)), ("$date", proposal.Date));
                break;

            case Sale:
                database.Execute(
                    "INSERT INTO sales_orders VALUES ($partner, $item, $quantity, $price, $date)",
                    ("$partner", proposal.Partner), ("$item", proposal.Item), ("$quantity", proposal.Quantity), ("$price", proposal.Price), ("$date", proposal.Date));
                break;
        }
    }

    private double HoursFor(Proposal proposal) => proposal.Quantity * Number("SELECT hours FROM products WHERE name = $item", ("$item", proposal.Item));

    private double FreeHours(Proposal proposal) => Number("SELECT coalesce(sum(hours - booked), 0) FROM weeks WHERE monday >= $date", ("$date", proposal.Date));

    private double Number(string sql, params (string Name, object? Value)[] values) =>
        database.Query(sql, row => Convert.ToDouble(row.GetValue(0), CultureInfo.InvariantCulture), values).Single();

    private static Proposal Read(Microsoft.Data.Sqlite.SqliteDataReader row) => new(
        row.GetInt32(0), row.GetInt32(1), row.GetString(2), row.GetString(3), row.GetString(4), row.GetString(5), row.GetInt32(6),
        row.IsDBNull(7) ? null : row.GetString(7), row.IsDBNull(8) ? null : row.GetDouble(8), row.IsDBNull(9) ? null : row.GetString(9),
        row.GetString(10), row.IsDBNull(11) ? null : row.GetString(11));
}
