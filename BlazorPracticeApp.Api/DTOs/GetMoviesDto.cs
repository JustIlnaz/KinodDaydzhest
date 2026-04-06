namespace BlazorPracticeApp.Api.DTOs
{
    public class GetMoviesDto
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public string? Description { get; set; }
        public int? GenreId { get; set; }
        public string? GenreName { get; set; }
        public DateTime ReleaseDate { get; set; }
        public float Rating { get; set; }
    }
}
