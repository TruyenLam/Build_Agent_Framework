using System.Globalization;
using System.Text;
using Microsoft.Data.Sqlite;

namespace AgentCompany.Company;

/// <summary>Something that a department wants to do. Nothing happens until a person says yes.</summary>
internal sealed record Proposal(
    int Id, int Task, string Department, string Kind, string Description, string Item, int Quantity, Sizes? Sizes,
    string? Partner, double? Price, string? Date, string Status, string? Result);

/// <summary>Saves proposals, and carries them out after a yes. The agents cannot call Decide.</summary>
internal sealed class Proposals(CompanyDatabase database, Factory factory)
{
    public const string Purchase = "purchase";
    public const string Production = "production";
    public const string Sale = "sale";

    private const string Columns = "id, task, department, kind, description, item, quantity, s, m, l, xl, partner, price, date, status, result";

    private readonly Lock _lock = new();

    public List<Proposal> List() => database.Query($"SELECT {Columns} FROM proposals ORDER BY id", Read);

    /// <summary>A new proposal replaces the one that still waits for the same thing. So a department can correct a mistake, and nothing is bought or made twice.</summary>
    public Proposal? ReplaceWaiting(string kind, string item, string? partner)
    {
        lock (_lock)
        {
            return database.Query(
                $"""
                UPDATE proposals SET status = 'replaced'
                WHERE status = 'waiting' AND kind = $kind AND item = $item AND (kind <> '{Sale}' OR partner = $partner COLLATE NOCASE) RETURNING {Columns}
                """,
                Read, ("$kind", kind), ("$item", item), ("$partner", partner)).SingleOrDefault();
        }
    }

    public Proposal Add(int task, string department, string kind, string description, string item, int quantity, Sizes? sizes = null, string? partner = null, double? price = null, string? date = null) =>
        database.Query(
            $"""
            INSERT INTO proposals (task, department, kind, description, item, quantity, s, m, l, xl, partner, price, date)
            VALUES ($task, $department, $kind, $description, $item, $quantity, $s, $m, $l, $xl, $partner, $price, $date) RETURNING {Columns}
            """,
            Read,
            ("$task", task), ("$department", department), ("$kind", kind), ("$description", description), ("$item", item),
            ("$quantity", quantity), ("$s", sizes?.S), ("$m", sizes?.M), ("$l", sizes?.L), ("$xl", sizes?.XL), ("$partner", partner), ("$price", price), ("$date", date)).Single();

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

    private string? FindProblem(Proposal proposal)
    {
        switch (proposal.Kind)
        {
            case Purchase:
                double balance = database.Query("SELECT balance FROM cash", row => row.GetDouble(0)).Single();
                return balance < proposal.Quantity * proposal.Price ? "There is not enough money in the bank." : null;

            case Production:
                Product product = factory.FindProduct(proposal.Item)!;
                string[] missing = [.. factory.GetNeeds(product, proposal.Sizes!, proposal.Date!).Where(need => need.Missing > 0).Select(need => $"{need.Missing} {need.Unit} of {need.Material}")];
                return missing.Length > 0 ? string.Create(CultureInfo.InvariantCulture, $"Missing on {proposal.Date}: {string.Join(", ", missing)}. Buy this first.")
                    : factory.Plan(product, proposal.Quantity, proposal.Date!).Sum(week => week.Pieces) < proposal.Quantity ? "There are not enough free hours from this week on."
                    : null;

            default:
                return null;
        }
    }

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
                // Reserve the materials and the hours. All commands run together, so there is never half a plan.
                Product product = factory.FindProduct(proposal.Item)!;
                var sql = new StringBuilder();
                var values = new List<(string, object?)>();
                foreach (Need need in factory.GetNeeds(product, proposal.Sizes!))
                {
                    int i = values.Count;
                    sql.AppendLine(CultureInfo.InvariantCulture, $"UPDATE materials SET reserved = reserved + $v{i} WHERE name = $v{i + 1};");
                    values.AddRange([($"$v{i}", need.Needed), ($"$v{i + 1}", need.Material)]);
                }

                foreach (WorkWeek week in factory.Plan(product, proposal.Quantity, proposal.Date!))
                {
                    int i = values.Count;
                    sql.AppendLine(CultureInfo.InvariantCulture, $"UPDATE weeks SET cutting_booked = cutting_booked + $v{i}, sewing_booked = sewing_booked + $v{i + 1} WHERE monday = $v{i + 2};");
                    values.AddRange([($"$v{i}", week.CuttingHours), ($"$v{i + 1}", week.SewingHours), ($"$v{i + 2}", week.Monday)]);
                }

                database.Execute(sql.ToString(), [.. values]);
                break;

            case Sale:
                database.Execute(
                    "INSERT INTO customer_orders SELECT partner, item, s, m, l, xl, price, date FROM proposals WHERE id = $id", ("$id", proposal.Id));
                break;
        }
    }

    private static Proposal Read(SqliteDataReader row) => new(
        row.GetInt32(0), row.GetInt32(1), row.GetString(2), row.GetString(3), row.GetString(4), row.GetString(5), row.GetInt32(6),
        row.IsDBNull(7) ? null : new Sizes(row.GetInt32(7), row.GetInt32(8), row.GetInt32(9), row.GetInt32(10)),
        row.IsDBNull(11) ? null : row.GetString(11), row.IsDBNull(12) ? null : row.GetDouble(12), row.IsDBNull(13) ? null : row.GetString(13),
        row.GetString(14), row.IsDBNull(15) ? null : row.GetString(15));
}
