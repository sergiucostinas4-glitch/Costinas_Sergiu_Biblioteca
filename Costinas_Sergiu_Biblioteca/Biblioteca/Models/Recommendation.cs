namespace Biblioteca.Models;

public record Recommendation(int BookId, string Title, float Score, bool Fallback);
