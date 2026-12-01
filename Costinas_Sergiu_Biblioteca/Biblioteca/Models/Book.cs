using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
namespace Biblioteca.Models;
public class Book
{
    public int ID { get; set; }
    [Required, StringLength(200)] public string Title { get; set; } = "";
    [Required, StringLength(120)] public string Author { get; set; } = "";
    [Precision(10, 2)] public decimal Price { get; set; }
    public int? GenreID { get; set; }
    public Genre? Genre { get; set; }
}
