using System.Diagnostics;
using Biblioteca.Data;
using Biblioteca.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Biblioteca.Controllers;

public class BooksController(LibraryContext context, DocumentIndex index, ILogger<BooksController> logger) : Controller
{
    private const int PageSize = 8; // A3: 8 cărți pe pagină

    public async Task<IActionResult> Index(string? sortOrder, string? currentFilter, string? searchString,
        int? pageNumber, int? genreId, int? publisherId, int? authorId, int? yearFrom, int? yearTo,
        decimal? priceMin, decimal? priceMax)
    {
        ViewData["CurrentSort"] = sortOrder;
        ViewData["TitleSortParm"] = sortOrder == "title" ? "title_desc" : "title";
        ViewData["PriceSortParm"] = sortOrder == "price" ? "price_desc" : "price";
        ViewData["AuthorSortParm"] = sortOrder == "author" ? "author_desc" : "author";
        if (searchString != null) pageNumber = 1; else searchString = currentFilter;
        ViewData["CurrentFilter"] = searchString;

        IQueryable<Book> books = context.Book.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(searchString)) books = books.Where(b => b.Title.Contains(searchString));
        if (genreId.HasValue) books = books.Where(b => b.GenreID == genreId);
        if (publisherId.HasValue) books = books.Where(b => b.Publishers.Any(p => p.ID == publisherId));
        if (authorId.HasValue) books = books.Where(b => b.AuthorID == authorId);
        if (yearFrom.HasValue) books = books.Where(b => b.Year >= yearFrom);
        if (yearTo.HasValue) books = books.Where(b => b.Year <= yearTo);
        if (priceMin.HasValue) books = books.Where(b => b.Price >= priceMin);
        if (priceMax.HasValue) books = books.Where(b => b.Price <= priceMax);

        books = sortOrder switch
        {
            "title" => books.OrderBy(b => b.Title),
            "title_desc" => books.OrderByDescending(b => b.Title),
            "price" => books.OrderBy(b => b.Price),
            "price_desc" => books.OrderByDescending(b => b.Price),
            "author" => books.OrderBy(b => b.Author == null ? "" : b.Author.LastName).ThenBy(b => b.Author == null ? "" : b.Author.FirstName),
            "author_desc" => books.OrderByDescending(b => b.Author == null ? "" : b.Author.LastName).ThenByDescending(b => b.Author == null ? "" : b.Author.FirstName),
            "year" => books.OrderBy(b => b.Year),
            "year_desc" => books.OrderByDescending(b => b.Year),
            "orders" => books.OrderBy(b => b.Orders.Count),
            "orders_desc" => books.OrderByDescending(b => b.Orders.Count),
            "price_default" => books.OrderByDescending(b => b.Price),
            "orders_default" => books.OrderByDescending(b => b.Orders.Count),
            "title_default" => books.OrderByDescending(b => b.Title),
            _ => books.OrderByDescending(b => b.Price) // B1: preț descrescător
        };

        ViewData["Genres"] = new SelectList(await context.Genre.AsNoTracking().OrderBy(g => g.Name).ToListAsync(), "ID", "Name", genreId);
        ViewData["Publishers"] = new SelectList(await context.Publisher.AsNoTracking().OrderBy(p => p.Name).ToListAsync(), "ID", "Name", publisherId);
        ViewData["Authors"] = new SelectList(await context.Author.AsNoTracking().OrderBy(a => a.LastName).ThenBy(a => a.FirstName).ToListAsync(), "ID", "FullName", authorId);
        var rows = books.Select(b => new BookListItem(b.ID, b.Title,
            b.Author == null ? "" : b.Author.FirstName + " " + b.Author.LastName,
            b.Genre == null ? "" : b.Genre.Name, b.Price, b.Orders.Count));
        ViewData["GenreId"] = genreId; ViewData["PublisherId"] = publisherId; ViewData["AuthorId"] = authorId;
        ViewData["YearFrom"] = yearFrom; ViewData["YearTo"] = yearTo; ViewData["PriceMin"] = priceMin; ViewData["PriceMax"] = priceMax;
        return View(await PaginatedList<BookListItem>.CreateAsync(rows, Math.Max(1, pageNumber ?? 1), PageSize));
    }

    // Utilizat pentru tabelul experimental A/B/C/D din fișa de laborator.
    public async Task<IActionResult> QueryComparison()
    {
        var results = new List<object>();
        for (var run = 1; run <= 2; run++)
        {
            foreach (var variant in new[] { "A", "B", "C", "D" })
            {
                context.ChangeTracker.Clear();
                var watch = Stopwatch.StartNew();
                int count;
                if (variant == "A")
                {
                    var list = await context.Book.AsNoTracking().ToListAsync();
                    foreach (var b in list) { _ = b.Author?.FullName; _ = b.Orders.Count; }
                    count = list.Count;
                }
                else if (variant == "B")
                {
                    var list = await context.Book.AsNoTracking().Include(b => b.Author).Include(b => b.Orders).ToListAsync();
                    count = list.Count;
                }
                else if (variant == "C")
                {
                    var list = await context.Book.AsNoTracking().ToListAsync();
                    foreach (var b in list) { await context.Entry(b).Reference(x => x.Author).LoadAsync(); await context.Entry(b).Collection(x => x.Orders).LoadAsync(); }
                    count = list.Count;
                }
                else
                {
                    var list = await context.Book.AsNoTracking().Select(b => new BookRow(b.Title,
                        b.Author == null ? "" : b.Author.FirstName + " " + b.Author.LastName, b.Orders.Count)).ToListAsync();
                    count = list.Count;
                }
                watch.Stop(); logger.LogInformation("QueryComparison run {Run}, variant {Variant}: {ElapsedMs} ms, books {Count}", run, variant, watch.ElapsedMilliseconds, count);
                results.Add(new { Run = run, Variant = variant, ElapsedMs = watch.ElapsedMilliseconds, Books = count });
            }
        }
        return Json(results);
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var book = await context.Book.Include(b => b.Author).Include(b => b.Genre)
            .Include(b => b.Orders).ThenInclude(o => o.Customer).AsNoTracking().FirstOrDefaultAsync(b => b.ID == id);
        return book == null ? NotFound() : View(book);
    }

    public async Task<IActionResult> Create()
    {
        await PopulateLists(); return View();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Title,Year,Price,Description,AuthorID,GenreID")] Book book)
    {
        if (ModelState.IsValid)
        {
            context.Add(book);
            await context.SaveChangesAsync();
            await index.IndexBookAsync(context, book.ID);
            return RedirectToAction(nameof(Index));
        }
        await PopulateLists(book.AuthorID, book.GenreID); return View(book);
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var book = await context.Book.FindAsync(id); if (book == null) return NotFound();
        await PopulateLists(book.AuthorID, book.GenreID);
        return View(new BookEditViewModel
        {
            ID = book.ID,
            Title = book.Title,
            Year = book.Year,
            Price = book.Price,
            Description = book.Description,
            AuthorID = book.AuthorID,
            GenreID = book.GenreID
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, BookEditViewModel vm)
    {
        if (id != vm.ID) return NotFound();
        if (!ModelState.IsValid)
        {
            await PopulateLists(vm.AuthorID, vm.GenreID);
            return View(vm);
        }

        var book = await context.Book.FindAsync(id);
        if (book == null) return NotFound();

        // Mapăm explicit proprietățile permise. IsFeatured nu face parte din ViewModel.
        book.Title = vm.Title;
        book.Year = vm.Year;
        book.Price = vm.Price;
        // Dacă cererea omite Description, păstrăm valoarea din DB; un câmp trimis gol o poate șterge intenționat.
        if (Request.HasFormContentType && Request.Form.ContainsKey(nameof(vm.Description)))
            book.Description = vm.Description;
        book.AuthorID = vm.AuthorID;
        book.GenreID = vm.GenreID;
        await context.SaveChangesAsync();
        await index.IndexBookAsync(context, book.ID);
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var book = await context.Book.Include(b => b.Author).Include(b => b.Genre).FirstOrDefaultAsync(b => b.ID == id);
        return book == null ? NotFound() : View(book);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var book = await context.Book.FindAsync(id);
        if (book != null)
        {
            context.Book.Remove(book);
            await context.SaveChangesAsync();
            await index.RemoveBookAsync(id);
        }
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateLists(int? authorId = null, int? genreId = null)
    {
        ViewData["AuthorID"] = new SelectList(await context.Author.OrderBy(a => a.LastName).ThenBy(a => a.FirstName).ToListAsync(), "ID", "FullName", authorId);
        ViewData["GenreID"] = new SelectList(await context.Genre.OrderBy(g => g.Name).ToListAsync(), "ID", "Name", genreId);
    }
}
