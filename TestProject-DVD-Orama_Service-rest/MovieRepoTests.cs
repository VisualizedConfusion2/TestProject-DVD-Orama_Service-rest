using DVD_Orama_Services_rest.Data;
using DVD_Orama_Services_rest.Models.Entities;
using DVD_Orama_Services_rest.Repos;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace DVD_Orama_Tests
{
    public class MovieRepoTests
    {
        // -----------------------------------------------------------------------
        // Helpers
        // -----------------------------------------------------------------------

        private AppDbContext CreateInMemoryContext(string dbName)
        {
            var opts = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(dbName)
                .Options;
            return new AppDbContext(opts);
        }

        private Movie SampleMovie(int id, string title = "Test Movie") => new Movie
        {
            MovieId = id,
            Title = title,
            Description = "A test film",
            Duration = 120,
            PublicationYear = 2020,
            PosterUrl = "https://example.com/poster.jpg"
        };

        // -----------------------------------------------------------------------
        // GetAllMoviesAsync
        // -----------------------------------------------------------------------

        [Fact]
        public async Task GetAllMoviesAsync_ReturnsAllMovies()
        {
            using var ctx = CreateInMemoryContext(nameof(GetAllMoviesAsync_ReturnsAllMovies));
            ctx.Movies.AddRange(SampleMovie(1, "Movie A"), SampleMovie(2, "Movie B"));
            await ctx.SaveChangesAsync();

            var repo = new MovieRepo(ctx);
            var result = await repo.GetAllMoviesAsync();

            Assert.Equal(2, result.Count);
        }

        [Fact]
        public async Task GetAllMoviesAsync_ReturnsEmpty_WhenNoMovies()
        {
            using var ctx = CreateInMemoryContext(nameof(GetAllMoviesAsync_ReturnsEmpty_WhenNoMovies));

            var repo = new MovieRepo(ctx);
            var result = await repo.GetAllMoviesAsync();

            Assert.Empty(result);
        }

        [Fact]
        public async Task GetAllMoviesAsync_MapsFieldsCorrectly()
        {
            using var ctx = CreateInMemoryContext(nameof(GetAllMoviesAsync_MapsFieldsCorrectly));
            ctx.Movies.Add(SampleMovie(1, "Correct Title"));
            await ctx.SaveChangesAsync();

            var repo = new MovieRepo(ctx);
            var result = await repo.GetAllMoviesAsync();

            var dto = result.Single();
            Assert.Equal(1, dto.MovieId);
            Assert.Equal("Correct Title", dto.Title);
            Assert.Equal(2020, dto.PublicationYear);
            Assert.Equal(120, dto.Duration);
        }

        // -----------------------------------------------------------------------
        // GetMovieByIdAsync
        // -----------------------------------------------------------------------

        [Fact]
        public async Task GetMovieByIdAsync_ReturnsMovie_WhenExists()
        {
            using var ctx = CreateInMemoryContext(nameof(GetMovieByIdAsync_ReturnsMovie_WhenExists));
            ctx.Movies.Add(SampleMovie(1, "Found"));
            await ctx.SaveChangesAsync();

            var repo = new MovieRepo(ctx);
            var result = await repo.GetMovieByIdAsync(1);

            Assert.NotNull(result);
            Assert.Equal("Found", result!.Title);
        }

        [Fact]
        public async Task GetMovieByIdAsync_ReturnsNull_WhenNotFound()
        {
            using var ctx = CreateInMemoryContext(nameof(GetMovieByIdAsync_ReturnsNull_WhenNotFound));

            var repo = new MovieRepo(ctx);
            var result = await repo.GetMovieByIdAsync(999);

            Assert.Null(result);
        }

        // -----------------------------------------------------------------------
        // CreateMovieAsync
        // -----------------------------------------------------------------------

        [Fact]
        public async Task CreateMovieAsync_AddsMovie_AndReturnsId()
        {
            using var ctx = CreateInMemoryContext(nameof(CreateMovieAsync_AddsMovie_AndReturnsId));

            var repo = new MovieRepo(ctx);
            var dto = new DVD_Orama_Services_rest.Models.DTOs.CreateMovieDto
            {
                Title = "New Movie",
                Description = "Desc",
                Duration = 90,
                PublicationYear = 2023,
                PosterUrl = "https://example.com/p.jpg"
            };

            var id = await repo.CreateMovieAsync(dto);

            Assert.True(id > 0);
            Assert.Single(ctx.Movies);
            Assert.Equal("New Movie", ctx.Movies.First().Title);
        }

        // -----------------------------------------------------------------------
        // UpdateMovieAsync
        // -----------------------------------------------------------------------

        [Fact]
        public async Task UpdateMovieAsync_ReturnsFalse_WhenMovieNotFound()
        {
            using var ctx = CreateInMemoryContext(nameof(UpdateMovieAsync_ReturnsFalse_WhenMovieNotFound));

            var repo = new MovieRepo(ctx);
            var result = await repo.UpdateMovieAsync(999,
                new DVD_Orama_Services_rest.Models.DTOs.CreateMovieDto { Title = "X" });

            Assert.False(result);
        }

        [Fact]
        public async Task UpdateMovieAsync_UpdatesFields_AndReturnsTrue()
        {
            using var ctx = CreateInMemoryContext(nameof(UpdateMovieAsync_UpdatesFields_AndReturnsTrue));
            ctx.Movies.Add(SampleMovie(1, "Old Title"));
            await ctx.SaveChangesAsync();

            var repo = new MovieRepo(ctx);
            var result = await repo.UpdateMovieAsync(1,
                new DVD_Orama_Services_rest.Models.DTOs.CreateMovieDto
                {
                    Title = "New Title",
                    Description = "Updated",
                    Duration = 150,
                    PublicationYear = 2024,
                    PosterUrl = "https://example.com/new.jpg"
                });

            Assert.True(result);
            var updated = ctx.Movies.Find(1)!;
            Assert.Equal("New Title", updated.Title);
            Assert.Equal(150, updated.Duration);
        }

        // -----------------------------------------------------------------------
        // DeleteMovieAsync
        // -----------------------------------------------------------------------

        [Fact]
        public async Task DeleteMovieAsync_ReturnsFalse_WhenNotFound()
        {
            using var ctx = CreateInMemoryContext(nameof(DeleteMovieAsync_ReturnsFalse_WhenNotFound));

            var repo = new MovieRepo(ctx);
            var result = await repo.DeleteMovieAsync(999);

            Assert.False(result);
        }

        [Fact]
        public async Task DeleteMovieAsync_RemovesMovie_AndReturnsTrue()
        {
            using var ctx = CreateInMemoryContext(nameof(DeleteMovieAsync_RemovesMovie_AndReturnsTrue));
            ctx.Movies.Add(SampleMovie(1));
            await ctx.SaveChangesAsync();

            var repo = new MovieRepo(ctx);
            var result = await repo.DeleteMovieAsync(1);

            Assert.True(result);
            Assert.Empty(ctx.Movies);
        }
    }
}