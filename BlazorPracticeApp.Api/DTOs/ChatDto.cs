namespace BlazorPracticeApp.Api.DTOs
{
    public class ChatDto
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public int? MovieId { get; set; }
        public bool IsPrivate { get; set; }
        public int CreatedById { get; set; }
        public string? CreatedByName { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<ChatMessageDto>? Messages { get; set; }
        public List<ChatParticipantDto>? Participants { get; set; }
    }

    public class ChatParticipantDto
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string? UserName { get; set; }
        public DateTime JoinedAt { get; set; }
    }
}
