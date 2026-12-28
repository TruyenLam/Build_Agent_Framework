using System.Collections.Concurrent;
using System.ComponentModel;
using ModelContextProtocol.Server;

namespace McpLesson;

/// <summary>The tools of the server. A real server reads the products from a database.</summary>
[McpServerToolType]
internal sealed class ShopTools
{
    private static readonly ConcurrentDictionary<int, Product> s_products = new(new Dictionary<int, Product>
    {
        [1] = new("Tent for two people", 120, 8),
        [2] = new("Family tent", 310, 2),
        [3] = new("Camping stove", 45, 0),
        [4] = new("Sleeping bag", 60, 25),
    });

    // ReadOnly tells the client that this tool changes nothing.
    [McpServerTool(ReadOnly = true), Description("Find products by a part of their name. Gives the number, name, price in euros and stock.")]
    public static string FindProducts([Description("A part of the name, such as 'tent'.")] string name)
    {
        Console.WriteLine($"[server] FindProducts(\"{name}\")");
        string[] found =
        [
            .. s_products
                .Where(item => item.Value.Name.Contains(name, StringComparison.OrdinalIgnoreCase))
                .OrderBy(item => item.Key)
                .Select(item => $"{item.Key}: {item.Value.Name}, {item.Value.Price} euros, {item.Value.Stock} in stock"),
        ];
        return found.Length == 0 ? "No product has this name." : string.Join("\n", found);
    }

    [McpServerTool, Description("Reserve a product for a customer.")]
    public static string ReserveProduct(
        [Description("The number of the product.")] int productNumber,
        [Description("How many to reserve, from 1 to 5.")] int quantity)
    {
        // Any program can call this server, so the server checks everything itself.
        if (quantity is < 1 or > 5)
        {
            return "Refused: the quantity must be from 1 to 5.";
        }

        while (s_products.TryGetValue(productNumber, out Product? product))
        {
            if (product.Stock < quantity)
            {
                return $"Refused: only {product.Stock} in stock.";
            }

            // TryUpdate fails if another caller changed the stock in the meantime. Then look again.
            if (s_products.TryUpdate(productNumber, product with { Stock = product.Stock - quantity }, product))
            {
                Console.WriteLine($"[server] Reserved {quantity} of {product.Name}");
                return $"Reserved {quantity} of {product.Name}.";
            }
        }

        return "Refused: there is no product with this number.";
    }

    private sealed record Product(string Name, int Price, int Stock);
}
