using System.Globalization;

namespace ShopEase.Core.Models;

public class Product
{
    public int ProductID { get; set; }

    public string Name { get; set; } = string.Empty;

    public decimal Price { get; set; }

    public string Category { get; set; } = string.Empty;

    public string FormatDetails()
    {
        string formattedPrice = Price.ToString("0.00", CultureInfo.InvariantCulture);
        return $"Product: {Name} | Price: ${formattedPrice} | Category: {Category}";
    }

    public void PrintDetails()
    {
        Console.WriteLine(FormatDetails());
    }
}
