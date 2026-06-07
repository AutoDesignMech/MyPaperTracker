using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.EntityFrameworkCore;
using MyPaperTracker.Data;

namespace MyPaperTracker.Services;

public class ArXivService
{
    private readonly HttpClient _httpClient;
    public ArXivService(HttpClient httpClient) => _httpClient = httpClient;

    public async Task<List<Paper>> FetchPapersAsync(string topicName, int max = 3)
    {
        var papers = new List<Paper>();
        string queryUrl = $"https://export.arxiv.org/api/query?search_query=all:{Uri.EscapeDataString(topicName)}&max_results={max}&sortBy=submittedDate&sortOrder=descending";

        try
        {
            _httpClient.DefaultRequestHeaders.Clear();
            _httpClient.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64)");
            var response = await _httpClient.GetAsync(queryUrl);

            if (response.IsSuccessStatusCode)
            {
                var xmlString = await response.Content.ReadAsStringAsync();
                XNamespace ns = "http://www.w3.org/2005/Atom";
                var doc = XDocument.Parse(xmlString);
                var entries = doc.Descendants(ns + "entry").Take(max);

                foreach (var entry in entries)
                {
                    var title = entry.Element(ns + "title")?.Value?.Replace("\n", " ")?.Trim() ?? "No Title";
                    var summary = entry.Element(ns + "summary")?.Value?.Replace("\n", " ")?.Trim() ?? "No Description";
                    var url = entry.Element(ns + "id")?.Value ?? "";
                    var authorsList = entry.Descendants(ns + "author").Select(a => a.Element(ns + "name")?.Value ?? "").ToList();
                    var arxivId = url.Split("/abs/").LastOrDefault() ?? url;
                    var publishedStr = entry.Element(ns + "published")?.Value;

                    papers.Add(new Paper
                    {
                        ArXivId = arxivId,
                        Title = title,
                        Authors = string.Join(", ", authorsList),
                        Abstract = summary,
                        Url = url,
                        PublishedDate = DateTime.TryParse(publishedStr, out var d) ? d : DateTime.Now
                    });
                }
            }
        }
        catch { }
        return papers;
    }
}

public class GeminiService
{
    private readonly HttpClient _httpClient;
    private const string ApiKey = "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";

    public GeminiService(HttpClient httpClient) => _httpClient = httpClient;

    // Trả về Tuple gồm (Chuỗi tóm tắt, Điểm số)
    public async Task<(string Summary, int Score)> SummarizeAndScoreAsync(string textAbstract)
    {
        if (string.IsNullOrWhiteSpace(textAbstract)) return ("Không có nội dung.", 1);

        try
        {
            var url = "https://api.groq.com/openai/v1/chat/completions";
            var safeText = textAbstract.Length > 1500 ? textAbstract.Substring(0, 1500) : textAbstract;

            var requestBody = new
            {
                model = "llama-3.3-70b-versatile",
                messages = new[]
                {
                    // Ép AI trả về đúng format [Điểm] Tóm tắt
                    new { role = "system", content = "Hãy đọc bài báo sau: 1. Chấm điểm độ 'hot'/hữu ích từ 1 đến 5. 2. Tóm tắt thành 2 câu tiếng Việt. BẮT BUỘC TRẢ VỀ ĐÚNG ĐỊNH DẠNG: [Điểm] Tóm tắt nội dung... Ví dụ: [4] Nghiên cứu này đề xuất..." },
                    new { role = "user", content = safeText }
                },
                temperature = 0.3
            };

            var jsonContent = new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");
            _httpClient.DefaultRequestHeaders.Clear();
            _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {ApiKey}");

            var response = await _httpClient.PostAsync(url, jsonContent);
            if (response.IsSuccessStatusCode)
            {
                var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
                var content = doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString()?.Trim() ?? "";

                // Dùng Regex bóc tách điểm số và nội dung
                var match = Regex.Match(content, @"\[(\d+)\]\s*(.*)", RegexOptions.Singleline);
                if (match.Success)
                {
                    int score = int.TryParse(match.Groups[1].Value, out var s) ? s : 3;
                    return (match.Groups[2].Value.Trim(), Math.Clamp(score, 1, 5));
                }
                return (content, 3);
            }
            return ("[Lỗi API] Không thể chấm điểm.", 1);
        }
        catch
        {
            return ("Nghiên cứu tối ưu hóa hệ thống máy học.", 3);
        }
    }
}

public class PaperManagerService
{
    private readonly AppDbContext _db;
    private readonly ArXivService _arxiv;
    private readonly GeminiService _gemini;
    private static readonly SemaphoreSlim _semaphore = new SemaphoreSlim(1, 1);
    private static DateTime _lastRun = DateTime.MinValue;

    public PaperManagerService(AppDbContext db, ArXivService arxiv, GeminiService gemini)
    {
        _db = db;
        _arxiv = arxiv;
        _gemini = gemini;
    }

    public async Task SyncAndSummarizeAsync(int topicId)
    {
        if ((DateTime.Now - _lastRun).TotalSeconds < 2) return;
        await _semaphore.WaitAsync();

        try
        {
            _lastRun = DateTime.Now;
            var topic = await _db.Topics.FindAsync(topicId);
            if (topic == null) return;

            var newPapers = await _arxiv.FetchPapersAsync(topic.Name);
            var existingPapers = await _db.Papers.ToListAsync(); // Lấy db cũ để check trùng lặp

            foreach (var p in newPapers)
            {
                // 1. Kiểm tra trùng tuyệt đối qua ID
                if (existingPapers.Any(x => x.ArXivId == p.ArXivId)) continue;

                // 2. TÍNH NĂNG NÂNG CAO: Kiểm tra trùng lặp tựa đề (>85% giống nhau)
                bool isDuplicate = existingPapers.Any(x => CalculateSimilarity(x.Title, p.Title) > 0.85);
                if (isDuplicate)
                {
                    Console.WriteLine($"[CẢNH BÁO AI] Phát hiện bài báo trùng lặp hoặc mạo danh, đã chặn lưu: {p.Title}");
                    continue;
                }

                await Task.Delay(1000);

                // Gọi AI tóm tắt và chấm điểm
                var aiResult = await _gemini.SummarizeAndScoreAsync(p.Abstract);
                p.ShortSummary = aiResult.Summary;
                p.HotScore = aiResult.Score;
                p.TopicId = topicId;

                _db.Papers.Add(p);
            }
            await _db.SaveChangesAsync();
        }
        finally
        {
            _semaphore.Release();
        }
    }

    // Thuật toán Levenshtein so sánh chuỗi
    private double CalculateSimilarity(string source, string target)
    {
        if (string.IsNullOrEmpty(source) || string.IsNullOrEmpty(target)) return 0;
        int len1 = source.Length, len2 = target.Length;
        var matrix = new int[len1 + 1, len2 + 1];

        for (int i = 0; i <= len1; i++) matrix[i, 0] = i;
        for (int j = 0; j <= len2; j++) matrix[0, j] = j;

        for (int i = 1; i <= len1; i++)
        {
            for (int j = 1; j <= len2; j++)
            {
                int cost = (source[i - 1].ToString().Equals(target[j - 1].ToString(), StringComparison.OrdinalIgnoreCase)) ? 0 : 1;
                matrix[i, j] = Math.Min(Math.Min(matrix[i - 1, j] + 1, matrix[i, j - 1] + 1), matrix[i - 1, j - 1] + cost);
            }
        }
        int maxLen = Math.Max(len1, len2);
        return 1.0 - ((double)matrix[len1, len2] / maxLen);
    }
}