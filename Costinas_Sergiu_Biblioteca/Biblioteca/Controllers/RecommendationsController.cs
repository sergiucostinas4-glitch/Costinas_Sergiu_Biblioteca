using Biblioteca.Models;
using Microsoft.AspNetCore.Mvc;
using Biblioteca.Services;

namespace Biblioteca.Controllers;

public class RecommendationsController(
    RecommendationService recommendationService) : Controller
{
    public async Task<IActionResult> Index(int userId = 1)
    {
        var results = await recommendationService.RecommendAsync(userId, 5);
        var recommendations = results
            .Select(result => new Recommendation(
                result.BookId, result.Title, result.Score, result.Fallback))
            .ToList();
        ViewBag.UserId = userId;
        return View(recommendations);
    }
}
