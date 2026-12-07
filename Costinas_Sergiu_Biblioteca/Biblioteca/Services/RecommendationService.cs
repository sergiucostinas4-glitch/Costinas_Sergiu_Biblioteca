using Biblioteca.Data;
using Biblioteca.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.ML;

namespace Biblioteca.Services;

public record RecommendationResult(int BookId, string Title, float Score, bool Fallback);

public class RecommendationService(
    LibraryContext db,
    PredictionEnginePool<BookRating, BookRatingPrediction> pool)
{
    public const int MinRatings = 8;

    public async Task<List<RecommendationResult>> RecommendAsync(
        int readerId, int top, CancellationToken cancellationToken = default)
    {
        int count = Math.Clamp(top <= 0 ? 5 : top, 1, 20);
        var ratedBookIds = await db.Rating
            .Where(rating => rating.ReaderId == readerId)
            .Select(rating => rating.BookID)
            .ToListAsync(cancellationToken);

        var candidates = await db.Book.AsNoTracking()
            .Where(book => !ratedBookIds.Contains(book.ID))
            .Select(book => new { book.ID, book.Title })
            .ToListAsync(cancellationToken);

        var recommendations = candidates
            .Select(book => new RecommendationResult(book.ID, book.Title,
                pool.Predict("BookRecommender", new BookRating
                {
                    UserId = readerId,
                    BookId = book.ID
                }).Score,
                false))
            .Where(recommendation => !float.IsNaN(recommendation.Score))
            .OrderByDescending(recommendation => recommendation.Score)
            .Take(count)
            .ToList();

        if (recommendations.Count > 0)
            return recommendations;

        var popular = await db.Rating.AsNoTracking()
            .Where(rating => !ratedBookIds.Contains(rating.BookID))
            .GroupBy(rating => rating.BookID)
            .Where(group => group.Count() >= MinRatings)
            .Select(group => new
            {
                BookId = group.Key,
                Average = group.Average(rating => rating.Stars)
            })
            .OrderByDescending(item => item.Average)
            .Take(count)
            .Join(db.Book.AsNoTracking(), rating => rating.BookId, book => book.ID,
                (rating, book) => new RecommendationResult(
                    book.ID, book.Title, (float)rating.Average, true))
            .ToListAsync(cancellationToken);

        return popular;
    }
}
