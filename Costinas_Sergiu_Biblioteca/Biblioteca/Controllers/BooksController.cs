using Biblioteca.Data;
using Biblioteca.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace Biblioteca.Controllers;
public class BooksController(LibraryContext context) : Controller
{
    private readonly LibraryContext _context = context;
    public async Task<IActionResult> Index() => View(await _context.Book.Include(b => b.Genre).ToListAsync());
    public async Task<IActionResult> Details(int? id)
    {
        if (id is null) return NotFound();
        var book = await _context.Book.Include(b => b.Genre).FirstOrDefaultAsync(m => m.ID == id);
        return book is null ? NotFound() : View(book);
    }
    public IActionResult Create() { ViewData["GenreID"] = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(_context.Genre, "ID", "Name"); return View(); }
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("ID,Title,Author,Price,GenreID")] Book book)
    {
        if (ModelState.IsValid) { _context.Add(book); await _context.SaveChangesAsync(); return RedirectToAction(nameof(Index)); }
        ViewData["GenreID"] = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(_context.Genre, "ID", "Name", book.GenreID); return View(book);
    }
    public async Task<IActionResult> Edit(int? id)
    {
        if (id is null) return NotFound();
        var book = await _context.Book.FindAsync(id);
        if (book is null) return NotFound();
        ViewData["GenreID"] = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(_context.Genre, "ID", "Name", book.GenreID); return View(book);
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("ID,Title,Author,Price,GenreID")] Book book)
    {
        if (id != book.ID) return NotFound();
        if (ModelState.IsValid) { try { _context.Update(book); await _context.SaveChangesAsync(); } catch (DbUpdateConcurrencyException) { if (!_context.Book.Any(e => e.ID == book.ID)) return NotFound(); else throw; } return RedirectToAction(nameof(Index)); }
        ViewData["GenreID"] = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(_context.Genre, "ID", "Name", book.GenreID); return View(book);
    }
    public async Task<IActionResult> Delete(int? id)
    {
        if (id is null) return NotFound();
        var book = await _context.Book.Include(b => b.Genre).FirstOrDefaultAsync(m => m.ID == id);
        return book is null ? NotFound() : View(book);
    }
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var book = await _context.Book.FindAsync(id);
        if (book is not null) { _context.Book.Remove(book); await _context.SaveChangesAsync(); }
        return RedirectToAction(nameof(Index));
    }
    private bool BookExists(int id) => _context.Book.Any(e => e.ID == id);
}
