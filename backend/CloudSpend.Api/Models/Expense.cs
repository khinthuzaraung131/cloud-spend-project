namespace CloudSpend.Api.Models;

public class Expense
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public decimal Amount { get; set; }
    public string Category { get; set; } = "Other";
    public DateOnly ExpenseDate { get; set; }
    public string? Notes { get; set; }
    public string? ReceiptKey { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public record ExpenseCreateDto(string Title, decimal Amount, string Category, DateOnly ExpenseDate, string? Notes, string? ReceiptKey);
public record ExpenseUpdateDto(string Title, decimal Amount, string Category, DateOnly ExpenseDate, string? Notes, string? ReceiptKey);
