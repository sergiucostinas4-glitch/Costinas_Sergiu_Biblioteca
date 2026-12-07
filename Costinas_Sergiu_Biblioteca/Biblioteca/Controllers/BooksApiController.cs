using Biblioteca.Api;
using Biblioteca.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Biblioteca.Controllers;

[ApiController]
[Route("api/books")]
public class BooksApiController(LibraryContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IEnumerable<BookDto>> GetAll(string? genre) =>
        await db.Book
            .Where(book => genre == null || book.Genre!.Name == genre)
            .Select(book => new BookDto(
                book.ID,
                book.Title,
                book.Author != null ? book.Author.FirstName + " " + book.Author.LastName : null,
                book.Genre != null ? book.Genre.Name : null,
                book.Price))
            .ToListAsync();

    [HttpGet("{id:int}")]
    public async Task<ActionResult<BookDto>> Get(int id)
    {
        var book = await db.Book
            .Where(item => item.ID == id)
            .Select(item => new BookDto(
                item.ID,
                item.Title,
                item.Author != null ? item.Author.FirstName + " " + item.Author.LastName : null,
                item.Genre != null ? item.Genre.Name : null,
                item.Price))
            .FirstOrDefaultAsync();

        if (book is null)
            return NotFound();

        return book;
    }
}
