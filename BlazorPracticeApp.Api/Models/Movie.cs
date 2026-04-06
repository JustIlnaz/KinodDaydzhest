using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BlazorPracticeApp.Api.Models
{
    public class Movie
    {
        [Key]
        public int Id { get; set; }
        public string? Name {  get; set; }
        public string? Description  { get; set; }
        public int? GenreId { get; set; }
        [ForeignKey("GenreId")]
        public Genre? Genre { get; set; }
        public DateTime ReleaseDate { get; set; }
        public float Rating { get; set; }
    }
}   
