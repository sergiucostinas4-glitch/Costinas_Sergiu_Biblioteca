using Biblioteca.Models;
using Microsoft.EntityFrameworkCore;
namespace Biblioteca.Data;
public class LibraryContext(DbContextOptions<LibraryContext> options) : DbContext(options)
{
    public DbSet<Book> Book { get; set; } = default!;
    public DbSet<Genre> Genre { get; set; } = default!;
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Genre>().HasData(
            new Genre { ID = 1, Name = "Roman" },
            new Genre { ID = 2, Name = "Istorie" },
            new Genre { ID = 3, Name = "Literatură universală" });
    }
}

