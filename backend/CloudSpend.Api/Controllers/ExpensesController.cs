using CloudSpend.Api.Data;
using CloudSpend.Api.Models;
using CloudSpend.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CloudSpend.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ExpensesController(AppDbContext db, R2StorageService storage) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Expense>>> GetAll([FromQuery] string? category, [FromQuery] int? year, [FromQuery] int? month)
    {
        var query = db.Expenses.AsQueryable();
        if (!string.IsNullOrWhiteSpace(category)) query = query.Where(x => x.Category == category);
        if (year.HasValue) query = query.Where(x => x.ExpenseDate.Year == year.Value);
        if (month.HasValue) query = query.Where(x => x.ExpenseDate.Month == month.Value);
        return Ok(await query.OrderByDescending(x => x.ExpenseDate).ThenByDescending(x => x.Id).ToListAsync());
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Expense>> Get(int id)
    {
        var item = await db.Expenses.FindAsync(id);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost]
    public async Task<ActionResult<Expense>> Create(ExpenseCreateDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Title) || dto.Amount <= 0 || string.IsNullOrWhiteSpace(dto.Category))
            return BadRequest("Title, positive amount and category are required.");
        var item = new Expense { Title = dto.Title.Trim(), Amount = dto.Amount, Category = dto.Category.Trim(),
            ExpenseDate = dto.ExpenseDate, Notes = dto.Notes, ReceiptKey = dto.ReceiptKey };
        db.Expenses.Add(item);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = item.Id }, item);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, ExpenseUpdateDto dto)
    {
        var item = await db.Expenses.FindAsync(id);
        if (item is null) return NotFound();
        if (string.IsNullOrWhiteSpace(dto.Title) || dto.Amount <= 0 || string.IsNullOrWhiteSpace(dto.Category))
            return BadRequest("Title, positive amount and category are required.");
        item.Title = dto.Title.Trim(); item.Amount = dto.Amount; item.Category = dto.Category.Trim();
        item.ExpenseDate = dto.ExpenseDate; item.Notes = dto.Notes; item.ReceiptKey = dto.ReceiptKey;
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
       {
        var item = await db.Expenses.FindAsync(id);
        if (item is null) return NotFound();
        if (!string.IsNullOrEmpty(item.ReceiptKey))
        {
            try { await storage.DeleteAsync(item.ReceiptKey); } catch { /* DB delete should still proceed */ }
        }
        db.Expenses.Remove(item);
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("summary")]
    public async Task<IActionResult> Summary([FromQuery] int? year, [FromQuery] int? month)
    {
        var now = DateOnly.FromDateTime(DateTime.UtcNow);
        var y = year ?? now.Year; var m = month ?? now.Month;
        var rows = await db.Expenses.Where(x => x.ExpenseDate.Year == y && x.ExpenseDate.Month == m).ToListAsync();
        return Ok(new {
            year = y, month = m, total = rows.Sum(x => x.Amount), count = rows.Count,
            categories = rows.GroupBy(x => x.Category).Select(g => new { category = g.Key, total = g.Sum(x => x.Amount), count = g.Count() }).OrderByDescending(g => g.total)
        });
    }
}
