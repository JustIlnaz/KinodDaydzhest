using BlazorPracticeApp.Api.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace BlazorPracticeApp.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class GenresController : ControllerBase
    {
        private readonly IGenreService _genreService;

        public GenresController(IGenreService genreService)
        {
            _genreService = genreService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAllGenres()
        {
            return await _genreService.GetAllGenres();
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetGenreById(int id)
        {
            return await _genreService.GetGenreById(id);
        }

        [HttpPost]
        public async Task<IActionResult> CreateGenre([FromBody] string name)
        {
            return await _genreService.CreateGenre(name);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateGenre(int id, [FromBody] string name)
        {
            return await _genreService.UpdateGenre(id, name);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteGenre(int id)
        {
            return await _genreService.DeleteGenre(id);
        }
    }
}
