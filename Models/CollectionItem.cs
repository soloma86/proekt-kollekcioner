namespace Kollekcioner.Models;

public sealed class CollectionItem
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public string Country { get; set; } = "";
    public int Year { get; set; }
    public string Condition { get; set; } = "";
    public decimal PurchasePrice { get; set; }
    public decimal EstimatedValue { get; set; }
    public string Notes { get; set; } = "";
}
