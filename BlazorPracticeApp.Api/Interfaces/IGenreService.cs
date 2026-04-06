using Microsoft.AspNetCore.Mvc;

namespace BlazorPracticeApp.Api.Interfaces
{
    public interface IGenreService
    {
        Task<IActionResult> GetAllGenres();
        Task<IActionResult> GetGenreById(int id);
        Task<IActionResult> CreateGenre(string name);
        Task<IActionResult> UpdateGenre(int id, string name);
        Task<IActionResult> DeleteGenre(int id);
    }
}
