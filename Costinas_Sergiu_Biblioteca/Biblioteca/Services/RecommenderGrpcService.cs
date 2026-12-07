using Biblioteca.Data;
using Biblioteca.Models;
using BibliotecaGrpc;
using Grpc.Core;
using Microsoft.EntityFrameworkCore;

namespace Biblioteca.Services;

public class RecommenderGrpcService(
    RecommendationService recommendationService,
    LibraryContext db,
    ILogger<RecommenderGrpcService> logger) : Recommender.RecommenderBase
{
    public override async Task<RecommendReply> Recommend(
        RecommendRequest request, ServerCallContext context)
    {
        ValidateRequest(request);
        var recommendations = await recommendationService.RecommendAsync(
            request.ReaderId, request.Top, context.CancellationToken);
        var reply = new RecommendReply();
        reply.Books.AddRange(recommendations.Select(ToMessage));
        return reply;
    }

    public override async Task StreamRecommendations(
        RecommendRequest request,
        IServerStreamWriter<BookScore> responseStream,
        ServerCallContext context)
    {
        ValidateRequest(request);
        var recommendations = await recommendationService.RecommendAsync(
            request.ReaderId, request.Top, context.CancellationToken);

        foreach (var recommendation in recommendations)
        {
            await responseStream.WriteAsync(ToMessage(recommendation));
            await Task.Delay(500, context.CancellationToken);
        }
    }

    public override async Task<RateSummary> RateBooks(
        IAsyncStreamReader<RatingInput> requestStream,
        ServerCallContext context)
    {
        int saved = 0;
        int rejected = 0;
        double sum = 0;

        await foreach (var rating in requestStream.ReadAllAsync(context.CancellationToken))
        {
            if (rating.ReaderId <= 0)
                throw new RpcException(new Status(
                    StatusCode.InvalidArgument,
                    "reader_id trebuie să fie un număr pozitiv."));

            if (rating.Stars is < 1 or > 5)
            {
                rejected++;
                continue;
            }

            if (rating.BookId <= 0 || !await db.Book.AnyAsync(
                    book => book.ID == rating.BookId, context.CancellationToken))
                throw new RpcException(new Status(
                    StatusCode.NotFound,
                    $"Cartea cu ID-ul {rating.BookId} nu există."));

            db.Rating.Add(new Rating
            {
                ReaderId = rating.ReaderId,
                BookID = rating.BookId,
                Stars = rating.Stars,
                CreatedAt = DateTime.UtcNow
            });
            saved++;
            sum += rating.Stars;
        }

        await db.SaveChangesAsync(context.CancellationToken);
        logger.LogInformation(
            "RateBooks: {Saved} evaluări salvate, {Rejected} respinse", saved, rejected);

        return new RateSummary
        {
            Saved = saved,
            Rejected = rejected,
            Average = saved == 0 ? 0 : sum / saved
        };
    }

    private static void ValidateRequest(RecommendRequest request)
    {
        if (request.ReaderId <= 0)
            throw new RpcException(new Status(
                StatusCode.InvalidArgument,
                "reader_id trebuie să fie un număr pozitiv."));

        if (request.Top > 20)
            throw new RpcException(new Status(
                StatusCode.InvalidArgument,
                "top poate fi cel mult 20."));
    }

    private static BookScore ToMessage(RecommendationResult recommendation) => new()
    {
        BookId = recommendation.BookId,
        Title = recommendation.Title,
        Score = recommendation.Score,
        Fallback = recommendation.Fallback,
        Label = recommendation.Fallback
            ? "Populară (cititor nou)"
            : recommendation.Score >= 4.0f
                ? "Foarte recomandată"
                : recommendation.Score >= 3.0f
                    ? "Recomandată"
                    : "Neutră"
    };
}
