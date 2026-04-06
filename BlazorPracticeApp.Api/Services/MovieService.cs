using BlazorPracticeApp.Api.ContextDatabase;
using BlazorPracticeApp.Api.DTOs;
using BlazorPracticeApp.Api.Interfaces;
using BlazorPracticeApp.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.EntityFrameworkCore;
using System.Net.NetworkInformation;

namespace BlazorPracticeApp.Api.Services
{
    public class MovieService : IMovieService
    {
        public readonly ContextDb context;

        public MovieService(ContextDb _context)
        {
            context = _context;
        }

        private static DateTime ToUtc(DateTime value)
        {
            if (value.Kind == DateTimeKind.Utc)
            {
                return value;

            }

            if (value.Kind == DateTimeKind.Unspecified)
            {
                return DateTime.SpecifyKind(value, DateTimeKind.Utc);
            }
            return value.ToUniversalTime();
        }

        public async Task<IActionResult> GetAllMovies()
        {
            var movies = await context.Movies.Include(m => m.Genre).ToListAsync();
            var result = movies.Select(m => new GetMoviesDto
            {
                Id = m.Id,
                Name = m.Name,
                Description = m.Description,
                GenreId = m.GenreId,
                GenreName = m.Genre?.Name,
                ReleaseDate = m.ReleaseDate,
                Rating = m.Rating
            }).ToList();

            return new OkObjectResult(new
            {
                status = true,
                list = result
            });
        }


        public async Task<IActionResult> GetMovieById(int id)
        {
            var movie = await context.Movies.Include(m => m.Genre).FirstOrDefaultAsync(m => m.Id == id);

            if (movie == null)
            {
                return new OkObjectResult(new
                {
                    status = false,
                    message = $"Фильм с id {id} не существует"
                });
            }

            var result = new GetMoviesDto
            {
                Id = movie.Id,
                Name = movie.Name,
                Description = movie.Description,
                GenreId = movie.GenreId,
                GenreName = movie.Genre?.Name,
                ReleaseDate = movie.ReleaseDate,
                Rating = movie.Rating
            };

            return new OkObjectResult(new
            {
                status = true,
                list = result
            });

        }


        public async Task<IActionResult> CreateMovie(NewMovieDto newMovie)
        {
            var movieName = await context.Movies.FirstOrDefaultAsync(m => m.Name == newMovie.Name);

            if (movieName == null)
            {
                var movie = new Movie()
                {
                    Name = newMovie.Name,
                    Description = newMovie.Description,
                    GenreId = newMovie.GenreId,
                    ReleaseDate = ToUtc(newMovie.ReleaseDate),
                    Rating = newMovie.Rating,
                };

                await context.Movies.AddAsync(movie);
                await context.SaveChangesAsync();

                return new OkObjectResult(new
                {
                    status = true,
                    message = "Фильм успешно добавлен"
                });
            }
            else
            {
                return new OkObjectResult(new
                {
                    status = false,
                    message = "Фильм с таким названием существует"
                });

            }
        }



        public async Task<IActionResult> UpdateMovie(int id, UpdateMovieDto updateMovie)
        {

            var movie = await context.Movies.FirstOrDefaultAsync(m => m.Id == id);

            if (movie == null)
            {
                return new OkObjectResult(new
                {
                    status = false,
                    message = $"Фильм с id {id} не существует"
                });
            }

            var existingMovie = await context.Movies.FirstOrDefaultAsync(p => p.Name == updateMovie.Name && p.Id != id);

            if (existingMovie != null)
            {
                return new OkObjectResult(new
                {
                    status = false,
                    message = "Такой фильм уже существует"
                });
            }

            movie.Name = updateMovie.Name;
            movie.Description = updateMovie.Description;
            movie.GenreId = updateMovie.GenreId;
            movie.ReleaseDate = ToUtc(updateMovie.ReleaseDate);
            movie.Rating = updateMovie.Rating;

            await context.SaveChangesAsync();

            return new OkObjectResult(new
            {
                status = true,
                message = "Фильм успешно обновлен"
            });
        }

        public async Task<IActionResult> DeleteMovie(int id)
        {
            var movie = context.Movies.FirstOrDefault(m => m.Id == id);

            if (movie != null)
            {
                context.Movies.Remove(movie);
                await context.SaveChangesAsync();

                return new OkObjectResult(new
                {
                    status = true,
                    message = "Фильм успешнло удален"
                });
            }
            else
            {
                return new OkObjectResult(new
                {
                    status = false,
                    message = $"Фильм с id {id} не существует"
                }
                );
            }

        }




    }
}

