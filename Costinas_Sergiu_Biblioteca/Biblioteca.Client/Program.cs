using BibliotecaGrpc;
using Grpc.Core;
using Grpc.Net.Client;

const string Address = "https://localhost:7230";
using var channel = GrpcChannel.ForAddress(Address);
var client = new Recommender.RecommenderClient(channel);

while (true)
{
    Console.WriteLine();
    Console.WriteLine("1 Unary · 2 Server streaming · 3 Client streaming");
    Console.WriteLine("4 Cititor invalid · 5 Top invalid · 6 Cold start · 7 Carte inexistentă · 0 Ieșire");
    Console.Write("> ");
    var choice = Console.ReadLine();
    if (choice is null)
        return;

    try
    {
        switch (choice)
        {
            case "1": await Unary(5, 3); break;
            case "2": await ServerStreaming(5); break;
            case "3": await ClientStreaming(false); break;
            case "4": await Unary(-3, 3); break;
            case "5": await Unary(5, 50); break;
            case "6": await Unary(999, 5); break;
            case "7": await ClientStreaming(true); break;
            case "0": return;
        }
    }
    catch (RpcException exception)
    {
        Console.WriteLine($"RpcException: {exception.StatusCode} · {exception.Status.Detail}");
    }
}

async Task Unary(int readerId, int top)
{
    var reply = await client.RecommendAsync(
        new RecommendRequest { ReaderId = readerId, Top = top });
    foreach (var book in reply.Books)
        Console.WriteLine(
            $"{book.BookId,3}  {book.Title,-40} {book.Score,5:0.00} {book.Label}");
}

async Task ServerStreaming(int readerId)
{
    using var call = client.StreamRecommendations(
        new RecommendRequest { ReaderId = readerId });
    await foreach (var book in call.ResponseStream.ReadAllAsync())
        Console.WriteLine(
            $"[{DateTime.Now:HH:mm:ss.fff}] {book.Title,-40} {book.Score,5:0.00} {book.Label}");
}

async Task ClientStreaming(bool useUnknownBook)
{
    var ratings = useUnknownBook
        ? new[] { (3, 5), (999, 4), (25, 2), (7, 9) }
        : new[] { (3, 5), (12, 4), (25, 2), (7, 9) };

    using var call = client.RateBooks();
    foreach (var (bookId, stars) in ratings)
        await call.RequestStream.WriteAsync(new RatingInput
        {
            ReaderId = 900,
            BookId = bookId,
            Stars = stars
        });
    await call.RequestStream.CompleteAsync();

    var summary = await call.ResponseAsync;
    Console.WriteLine(
        $"Salvate: {summary.Saved} · Respinse: {summary.Rejected} · Media: {summary.Average:0.00}");
}
