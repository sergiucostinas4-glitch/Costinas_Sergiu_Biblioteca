namespace Biblioteca.Models;

public class Rating
{
    public int ID { get; set; }
    public int ReaderId { get; set; }
    public int BookID { get; set; }
    public int Stars { get; set; }
    public DateTime CreatedAt { get; set; }
    public Book Book { get; set; } = null!;
}
