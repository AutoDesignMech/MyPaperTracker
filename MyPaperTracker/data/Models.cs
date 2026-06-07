using System.ComponentModel.DataAnnotations;

namespace MyPaperTracker.Data;

public class User
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public List<Topic> Topics { get; set; } = new();
}

public class Topic
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    // Khóa ngoại liên kết với User (Mỗi người có danh sách chủ đề riêng)
    public int UserId { get; set; }
    public User? User { get; set; }

    public List<Paper> Papers { get; set; } = new();
}

public class Paper
{
    public int Id { get; set; }
    public string ArXivId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Authors { get; set; } = string.Empty;
    public string Abstract { get; set; } = string.Empty;
    public string ShortSummary { get; set; } = string.Empty;
    public int HotScore { get; set; } = 3; // AI Chấm điểm đáng đọc (1-5)
    public string Url { get; set; } = string.Empty;
    public DateTime PublishedDate { get; set; }
    public bool IsFavorite { get; set; } = false;

    public int TopicId { get; set; }
    public Topic? Topic { get; set; }
}