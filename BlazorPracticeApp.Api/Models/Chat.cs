using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BlazorPracticeApp.Api.Models
{
    public class Chat
    {
        [Key]
        public int Id { get; set; }
        public string? Name { get; set; }
        public int? MovieId { get; set; }
        public bool IsPrivate { get; set; }
        public int CreatedById { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
