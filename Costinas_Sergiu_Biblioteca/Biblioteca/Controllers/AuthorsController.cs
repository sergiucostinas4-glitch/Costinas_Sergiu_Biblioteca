using Biblioteca.Data;
using Biblioteca.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Biblioteca.Controllers;

public class AuthorsController(LibraryContext context) : Controller
{
    public async Task<IActionResult> Index() => View(await context.Author.AsNoTracking().OrderBy(a => a.LastName).ThenBy(a => a.FirstName).ToListAsync());

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var author = await context.Author.AsNoTracking().FirstOrDefaultAsync(a => a.ID == id);
        if (author == null) return NotFound();
        var books = await context.Book.AsNoTracking().Where(b => b.AuthorID == id)
            .Select(b => new { b.Title, Genre = b.Genre == null ? "" : b.Genre.Name, b.Price, Orders = b.Orders.Count })
            .OrderBy(b => b.Title).ToListAsync();
        ViewBag.Books = books;
        ViewBag.BookCount = await context.Book.CountAsync(b => b.AuthorID == id);
        ViewBag.TotalOrders = books.Sum(b => b.Orders);
        ViewBag.AveragePrice = await context.Book.Where(b => b.AuthorID == id).Select(b => (decimal?)b.Price).AverageAsync() ?? 0m; // B1
        return View(author);
    }

    public IActionResult Create() => View();
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("FirstName,LastName")] Author author)
    {
        if (ModelState.IsValid) { context.Add(author); await context.SaveChangesAsync(); return RedirectToAction(nameof(Index)); }
        return View(author);
    }
    public async Task<IActionResult> Edit(int? id) { if (id == null) return NotFound(); var a = await context.Author.FindAsync(id); return a == null ? NotFound() : View(a); }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("ID,FirstName,LastName")] Author author)
    {
        if (id != author.ID) return NotFound();
        if (!ModelState.IsValid) return View(author);
        var stored = await context.Author.FindAsync(id); if (stored == null) return NotFound();
        stored.FirstName = author.FirstName; stored.LastName = author.LastName; await context.SaveChangesAsync(); return RedirectToAction(nameof(Index));
    }
    public async Task<IActionResult> Delete(int? id) { if (id == null) return NotFound(); var a = await context.Author.FindAsync(id); return a == null ? NotFound() : View(a); }
    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id) { var a = await context.Author.FindAsync(id); if (a != null) { context.Author.Remove(a); await context.SaveChangesAsync(); } return RedirectToAction(nameof(Index)); }
}
