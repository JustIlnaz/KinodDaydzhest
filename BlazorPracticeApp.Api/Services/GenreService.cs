using BlazorPracticeApp.Api.ContextDatabase;
using BlazorPracticeApp.Api.Interfaces;
using BlazorPracticeApp.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BlazorPracticeApp.Api.Services
{
    public class GenreService : IGenreService
    {
        private readonly ContextDb context;

        public GenreService(ContextDb _context)
        {
            context = _context;
        }

        public async Task<IActionResult> GetAllGenres()
        {
            var genres = await context.Genres.ToListAsync();
            return new OkObjectResult(new
            {
                status = true,
                list = genres
            });
        }

        public async Task<IActionResult> GetGenreById(int id)
        {
            var genre = await context.Genres.FindAsync(id);

            if (genre == null)
            {
                return new OkObjectResult(new
                {
                    status = false,
                    message = $"Жанр с id {id} не существует"
                });
            }

            return new OkObjectResult(new
            {
                status = true,
                genre = genre
            });
        }

        public async Task<IActionResult> CreateGenre(string name)
        {
            var existingGenre = await context.Genres.FirstOrDefaultAsync(g => g.Name == name);

            if (existingGenre != null)
            {
                return new OkObjectResult(new
                {
                    status = false,
                    message = "Жанр с таким названием уже существует"
                });
            }

            var genre = new Genre { Name = name };
            await context.Genres.AddAsync(genre);
            await context.SaveChangesAsync();

            return new OkObjectResult(new
            {
                status = true,
                message = "Жанр успешно добавлен",
                genre = genre
            });
        }

        public async Task<IActionResult> UpdateGenre(int id, string name)
        {
            var genre = await context.Genres.FindAsync(id);

            if (genre == null)
            {
                return new OkObjectResult(new
                {
                    status = false,
                    message = $"Жанр с id {id} не существует"
                });
            }

            var existingGenre = await context.Genres.FirstOrDefaultAsync(g => g.Name == name && g.Id != id);

            if (existingGenre != null)
            {
                return new OkObjectResult(new
                {
                    status = false,
                    message = "Жанр с таким названием уже существует"
                });
            }

            genre.Name = name;
            await context.SaveChangesAsync();

            return new OkObjectResult(new
            {
                status = true,
                message = "Жанр успешно обновлен",
                genre = genre
            });
        }

        public async Task<IActionResult> DeleteGenre(int id)
        {
            var genre = await context.Genres.FindAsync(id);

            if (genre == null)
            {
                return new OkObjectResult(new
                {
                    status = false,
                    message = $"Жанр с id {id} не существует"
                });
            }

            var moviesWithGenre = await context.Movies.AnyAsync(m => m.GenreId == id);

            if (moviesWithGenre)
            {
                return new OkObjectResult(new
                {
                    status = false,
                    message = "Невозможно удалить жанр, так как он используется в фильмах"
                });
            }

            context.Genres.Remove(genre);
            await context.SaveChangesAsync();

            return new OkObjectResult(new
            {
                status = true,
                message = "Жанр успешно удален"
            });
        }
    }
}
