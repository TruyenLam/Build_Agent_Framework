using System.Text.Json;

namespace SupportAssistant;

/// <summary>Keeps the numbers of all refunded orders in a file, so that they survive a restart.</summary>
internal sealed class RefundFile(string file)
{
    private readonly Lock _lock = new();

    public bool Contains(int orderNumber)
    {
        lock (_lock)
        {
            return Load().Contains(orderNumber);
        }
    }

    /// <summary>Adds the order and saves the file. Returns false if the order was already there.</summary>
    public bool TryAdd(int orderNumber)
    {
        // The lock lets only one refund at a time check and write. Without it, two could both see "not refunded".
        lock (_lock)
        {
            HashSet<int> refunded = Load();
            if (!refunded.Add(orderNumber))
            {
                return false;
            }

            // Write a new file first and then swap it in. If the power goes out while writing, the old file is still complete.
            string temporary = file + ".new";
            File.WriteAllText(temporary, JsonSerializer.Serialize(refunded));
            File.Move(temporary, file, overwrite: true);
            return true;
        }
    }

    private HashSet<int> Load() =>
        File.Exists(file) ? JsonSerializer.Deserialize<HashSet<int>>(File.ReadAllText(file)) ?? [] : [];
}
