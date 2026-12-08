using System.ComponentModel;
using Biblioteca.Data;
using Biblioteca.Models;
using Biblioteca.Services;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;

namespace Biblioteca.Mcp;

public record BookInfo(int Id, string Title, string? Author, string? Genre, int Year, decimal Price);

public record BookDetails(int Id, string Title, string? Author, string? Genre, int Year,
    decimal Price, string? Description, int Orders);

[McpServerToolType]
public class LibraryTools
{
    [McpServerTool(Name = "search_books", ReadOnly = true, Destructive = false, OpenWorld = false)]
    [Description("Caută cărți în catalogul Bibliotecii după un cuvânt din titlu sau din numele autorului. " +
                 "Întoarce cel mult 10 cărți, cu ID, titlu, autor, gen, an și preț.")]
    public static async Task<List<BookInfo>> SearchBooks(
        LibraryContext db,
        [Description("Cuvântul căutat, de exemplu 'Rebreanu' sau 'Ion'.")] string query,
        CancellationToken ct)
    {
        var term = query.Trim();
        return await db.Book.AsNoTracking()
            .Where(book => book.Title.Contains(term)
                || (book.Author != null &&
                    (book.Author.LastName.Contains(term) || book.Author.FirstName.Contains(term))))
            .OrderBy(book => book.Title)
            .Take(10)
            .Select(book => new BookInfo(
                book.ID,
                book.Title,
                book.Author == null ? null : book.Author.FirstName + " " + book.Author.LastName,
                book.Genre == null ? null : book.Genre.Name,
                book.Year,
                book.Price))
            .ToListAsync(ct);
    }

    [McpServerTool(Name = "get_book_details", ReadOnly = true, Destructive = false, OpenWorld = false)]
    [Description("Întoarce detaliile unei cărți după ID: autor, gen, an, preț, descriere și numărul de comenzi. " +
                 "Dacă nu știi ID-ul, caută întâi cartea cu search_books.")]
    public static async Task<BookDetails?> GetBookDetails(
        LibraryContext db,
        [Description("ID-ul cărții din catalog.")] int bookId,
        CancellationToken ct)
    {
        return await db.Book.AsNoTracking()
            .Where(book => book.ID == bookId)
            .Select(book => new BookDetails(
                book.ID,
                book.Title,
                book.Author == null ? null : book.Author.FirstName + " " + book.Author.LastName,
                book.Genre == null ? null : book.Genre.Name,
                book.Year,
                book.Price,
                book.Description,
                book.Orders.Count()))
            .FirstOrDefaultAsync(ct);
    }

    [McpServerTool(Name = "recommend_books", ReadOnly = true, Destructive = false, OpenWorld = false)]
    [Description("Recomandă cărți unui cititor după evaluările lui, folosind modelul ML.NET al Bibliotecii. " +
                 "Pentru un cititor fără evaluări întoarce cărți populare (Fallback = true).")]
    public static Task<List<RecommendationResult>> RecommendBooks(
        RecommendationService recommendations,
        [Description("ID-ul cititorului (ReaderId).")]
        int readerId,
        [Description("Câte recomandări (1–10). Implicit 5.")]
        int top = 5,
        CancellationToken ct = default)
    {
        return recommendations.RecommendAsync(readerId, Math.Clamp(top, 1, 10), ct);
    }

    [McpServerTool(Name = "top_books_by_price", ReadOnly = true, Destructive = false, OpenWorld = false)]
    [Description("Întoarce cele mai scumpe sau cele mai ieftine cărți din catalog.")]
    public static async Task<List<BookInfo>> TopBooksByPrice(
        LibraryContext db,
        [Description("true = cele mai scumpe; false = cele mai ieftine.")] bool mostExpensive,
        [Description("Câte cărți (1–10). Implicit 3.")] int top = 3,
        CancellationToken ct = default)
    {
        IQueryable<Book> books = db.Book.AsNoTracking();
        books = mostExpensive
            ? books.OrderByDescending(book => book.Price)
            : books.OrderBy(book => book.Price);
        return await books.Take(Math.Clamp(top, 1, 10))
            .Select(book => new BookInfo(
                book.ID,
                book.Title,
                book.Author == null ? null : book.Author.FirstName + " " + book.Author.LastName,
                book.Genre == null ? null : book.Genre.Name,
                book.Year,
                book.Price))
            .ToListAsync(ct);
    }

    [McpServerTool(Name = "books_by_author", ReadOnly = true, Destructive = false, OpenWorld = false)]
    [Description("Caută cărțile unui autor după numele sau prenumele lui și întoarce titlul, genul, anul și prețul.")]
    public static async Task<List<BookInfo>> BooksByAuthor(
        LibraryContext db,
        [Description("Numele sau prenumele autorului, de exemplu Rebreanu.")] string authorName,
        CancellationToken ct = default)
    {
        var term = authorName.Trim();
        return await db.Book.AsNoTracking()
            .Where(book => book.Author != null &&
                (book.Author.LastName.Contains(term) || book.Author.FirstName.Contains(term)))
            .OrderBy(book => book.Title)
            .Take(20)
            .Select(book => new BookInfo(
                book.ID,
                book.Title,
                book.Author == null ? null : book.Author.FirstName + " " + book.Author.LastName,
                book.Genre == null ? null : book.Genre.Name,
                book.Year,
                book.Price))
            .ToListAsync(ct);
    }
}
