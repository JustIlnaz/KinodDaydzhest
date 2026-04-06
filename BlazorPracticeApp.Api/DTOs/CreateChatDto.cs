namespace BlazorPracticeApp.Api.DTOs
{
    public class CreateChatDto
    {
        public string? Name { get; set; }
        public int? MovieId { get; set; }
        public bool IsPrivate { get; set; }
        public List<int>? ParticipantIds { get; set; }
    }
}
