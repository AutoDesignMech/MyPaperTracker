using System.ComponentModel.DataAnnotations;

namespace MyPaperTracker.Data;

public class User
{
    public int Id { get; set; }
    public string Username { get; set; } = "testuser"; // Hardcode cho MVP
}

public class Topic
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public List<Paper> Papers { get; set; } = new();
}

public class Paper
{
    public int Id { get; set; }
    public string ArXivId { get; set; } = string.Empty; // Dùng để check trùng
    public string Title { get; set; } = string.Empty;
    public string Authors { get; set; } = string.Empty;
    public string Abstract { get; set; } = string.Empty;
    public string ShortSummary { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public DateTime PublishedDate { get; set; }
    public bool IsFavorite { get; set; } = false;

    public int TopicId { get; set; }
    public Topic? Topic { get; set; }
}