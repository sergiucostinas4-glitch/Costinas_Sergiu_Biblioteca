using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Biblioteca.Data;
using Biblioteca.Models;
using Biblioteca.Services;
using Microsoft.EntityFrameworkCore;

namespace Biblioteca.Api;

public record BookDto(int Id, string Title, string? Author, string? Genre, decimal Price);

public record NewBookDto(
    [property: Required, StringLength(200)] string Title,
    [property: Range(1.0, 10000.0)] decimal Price,
    int? AuthorID,
    int? GenreID);

public record PriceDto([property: Range(1.0, 10000.0)] decimal Price);

public static class LibraryApi
{
    public static void MapLibraryApi(this WebApplication app)
    {
        var books = app.MapGroup("/api/v2/books").WithTags("Books - Minimal API");

        books.MapGet("/", async (string? genre, int? page, LibraryContext db) =>
        {
            const int pageSize = 5;
            var currentPage = Math.Max(page ?? 1, 1);
            var result = await db.Book
                .Where(book => genre == null || book.Genre!.Name == genre)
                .OrderBy(book => book.ID)
                .Skip((currentPage - 1) * pageSize)
                .Take(pageSize)
                .Select(book => new BookDto(
                    book.ID,
                    book.Title,
                    book.Author != null ? book.Author.FirstName + " " + book.Author.LastName : null,
                    book.Genre != null ? book.Genre.Name : null,
                    book.Price))
                .ToListAsync();

            return Results.Ok(result);
        }).WithName("ListBooks");

        books.MapGet("/{id:int}", async Task<Results<Ok<BookDto>, NotFound>> (
            int id, LibraryContext db) =>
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

            return book is null ? TypedResults.NotFound() : TypedResults.Ok(book);
        }).WithName("GetBook");

        books.MapPost("/", async (NewBookDto input, LibraryContext db) =>
        {
            var errors = DataAnnotationsValidation.Validate(input);
            if (errors.Count > 0)
                return Results.ValidationProblem(errors);

            var book = new Book
            {
                Title = input.Title,
                Price = input.Price,
                AuthorID = input.AuthorID,
                GenreID = input.GenreID
            };

            db.Book.Add(book);
            await db.SaveChangesAsync();

            return Results.Created($"/api/v2/books/{book.ID}",
                new BookDto(book.ID, book.Title, null, null, book.Price));
        })
        .ProducesValidationProblem()
        .WithName("CreateBook");

        books.MapPatch("/{id:int}", async (int id, PriceDto input, LibraryContext db) =>
        {
            var errors = DataAnnotationsValidation.Validate(input);
            if (errors.Count > 0)
                return Results.ValidationProblem(errors);

            var book = await db.Book.FindAsync(id);
            if (book is null)
                return Results.NotFound();

            book.Price = input.Price;
            await db.SaveChangesAsync();
            return Results.NoContent();
        })
        .ProducesValidationProblem()
        .WithName("UpdateBookPrice");

        books.MapDelete("/{id:int}", async (int id, LibraryContext db) =>
        {
            var book = await db.Book.FindAsync(id);
            if (book is null)
                return Results.NotFound();

            db.Book.Remove(book);
            await db.SaveChangesAsync();
            return Results.NoContent();
        }).WithName("DeleteBook");

        var readers = app.MapGroup("/api/v2/readers").WithTags("Readers - Minimal API");
        readers.MapGet("/{readerId:int}/recommendations", async Task<IResult> (
            int readerId, int? top, RecommendationService recommendationService,
            CancellationToken cancellationToken) =>
        {
            if (readerId <= 0)
                return Results.BadRequest(new { error = "reader_id trebuie să fie un număr pozitiv." });
            if (top > 20)
                return Results.BadRequest(new { error = "top poate fi cel mult 20." });

            var recommendations = await recommendationService.RecommendAsync(
                readerId, top ?? 5, cancellationToken);
            return Results.Ok(recommendations);
        }).WithName("GetReaderRecommendations");
    }
}
