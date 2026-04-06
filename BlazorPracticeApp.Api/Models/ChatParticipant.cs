using System.ComponentModel.DataAnnotations;

namespace BlazorPracticeApp.Api.Models
{
    public class ChatParticipant
    {
        public int Id { get; set; }
        public int ChatId { get; set; }
        public int UserId { get; set; }
        public DateTime JoinedAt { get; set; }
    }
}
