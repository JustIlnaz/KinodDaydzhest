namespace BlazorPracticeApp.ApiRequest.Models
{
    public class Chat
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public int? MovieId { get; set; }
        public bool IsPrivate { get; set; }
        public int CreatedById { get; set; }
        public string? CreatedByName { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<ChatMessage>? Messages { get; set; }
        public List<ChatParticipant>? Participants { get; set; }
    }

    public class ChatMessage
    {
        public int Id { get; set; }
        public int ChatId { get; set; }
        public int UserId { get; set; }
        public string? UserName { get; set; }
        public string? Content { get; set; }
        public string? ImageUrl { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    public class ChatParticipant
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string? UserName { get; set; }
        public DateTime JoinedAt { get; set; }
    }
}
