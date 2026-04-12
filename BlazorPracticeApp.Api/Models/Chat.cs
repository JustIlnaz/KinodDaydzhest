using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BlazorPracticeApp.Api.Models
{
    public class Chat
    {
        [Key]
        public int Id { get; set; }

        public string? Name { get; set; }

        public bool IsPrivate { get; set; }

        public int? MovieId { get; set; }

        [ForeignKey(nameof(MovieId))]
        public Movie? Movie { get; set; }

        public int CreatedById { get; set; }

        [ForeignKey(nameof(CreatedById))]
        public User CreatedBy { get; set; } = null!;

        public DateTime CreatedAt { get; set; }

        public ICollection<ChatParticipant> Participants { get; set; } = new List<ChatParticipant>();

        public ICollection<ChatMessage> Messages { get; set; } = new List<ChatMessage>();
    }
}
