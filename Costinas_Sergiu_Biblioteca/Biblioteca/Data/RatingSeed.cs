using System.Globalization;
using Biblioteca.Models;

namespace Biblioteca.Data;

public static class RatingSeed
{
    public static void Seed(LibraryContext context, string csvPath)
    {
        if (context.Rating.Any() || !File.Exists(csvPath))
            return;

        var bookIds = context.Book.Select(book => book.ID).ToHashSet();
        var ratings = new List<Rating>();

        foreach (var line in File.ReadLines(csvPath).Skip(1))
        {
            var columns = line.Split(',');
            if (columns.Length != 3 ||
                !int.TryParse(columns[0], CultureInfo.InvariantCulture, out int readerId) ||
                !int.TryParse(columns[1], CultureInfo.InvariantCulture, out int bookId) ||
                !int.TryParse(columns[2], CultureInfo.InvariantCulture, out int stars))
                continue;

            if (readerId <= 0 || !bookIds.Contains(bookId) || stars is < 1 or > 5)
                continue;

            ratings.Add(new Rating
            {
                ReaderId = readerId,
                BookID = bookId,
                Stars = stars,
                CreatedAt = DateTime.UtcNow
            });
        }

        if (ratings.Count == 0)
            return;

        context.Rating.AddRange(ratings);
        context.SaveChanges();
    }
}
