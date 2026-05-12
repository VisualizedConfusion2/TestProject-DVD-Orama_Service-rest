using DVD_Orama_Services_rest.Data;
using DVD_Orama_Services_rest.Models.DTOs;
using DVD_Orama_Services_rest.Repos;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace DVD_Orama_Services_rest.Tests
{
    public class MovieSearchTests : IAsyncLifetime
    {
        private AppDbContext _context = null!;
        private MovieRepo _repo = null!;



        public async Task InitializeAsync()
        {
            var config = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.Test.json", optional: false)
                .Build();

            var connectionString = config.GetConnectionString("DefaultConnection");

            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlServer(connectionString)
                .Options;

            _context = new AppDbContext(options);
            _repo = new MovieRepo(_context);

            await _context.Database.CanConnectAsync();
        }

        public async Task DisposeAsync()
        {
            await _context.DisposeAsync();
        }

        // -----------------------------------------------------------------------
        // Title search tests
        // -----------------------------------------------------------------------

        [Theory]
        [InlineData("a")]
        [InlineData("the")]
        [InlineData("ar")]
        public async Task Search_ByTitle_ReturnsOnlyMatchingTitles(string titleTerm)
        {
            // Arrange: ask the DB what we expect
            var expectedIds = await _context.Movies
                .Where(m => m.Title.Contains(titleTerm))
                .Select(m => m.MovieId)
                .ToListAsync();

            // Act
            var results = await _repo.SearchMoviesAsync(new MovieSearchDto { Title = titleTerm });

            // Assert: same set of IDs, regardless of order
            Assert.Equal(expectedIds.OrderBy(x => x), results.Select(r => r.MovieId).OrderBy(x => x));
        }

        [Fact]
        public async Task Search_ByTitle_NoMatch_ReturnsEmpty()
        {
            var results = await _repo.SearchMoviesAsync(new MovieSearchDto { Title = "xqzjklmnop" });
            Assert.Empty(results);
        }

        // -----------------------------------------------------------------------
        // Publication year tests
        // -----------------------------------------------------------------------

        [Theory]
        [InlineData(2000)]
        [InlineData(2010)]
        [InlineData(2020)]
        public async Task Search_ByPublicationYear_ReturnsOnlyMatchingYear(int year)
        {
            var expectedIds = await _context.Movies
                .Where(m => m.PublicationYear == year)
                .Select(m => m.MovieId)
                .ToListAsync();

            var results = await _repo.SearchMoviesAsync(new MovieSearchDto { PublicationYear = year });

            Assert.Equal(expectedIds.OrderBy(x => x), results.Select(r => r.MovieId).OrderBy(x => x));
        }

        // -----------------------------------------------------------------------
        // Genre tests
        // -----------------------------------------------------------------------

        [Theory]
        [InlineData("Action")]
        [InlineData("Drama")]
        [InlineData("Fantasy")]
        public async Task Search_ByGenre_ReturnsOnlyMoviesWithThatGenre(string genre)
        {
            // Ask DB which movies have this genre
            var expectedIds = await _context.MoviesGenresMap
                .Join(_context.Genres,
                    map => map.GenreId,
                    g => g.GenreId,
                    (map, g) => new { map.MovieId, g.GenreName })
                .Where(x => x.GenreName == genre)
                .Select(x => x.MovieId)
                .Distinct()
                .ToListAsync();

            var results = await _repo.SearchMoviesAsync(new MovieSearchDto { Genres = new List<string> { genre } });

            Assert.Equal(expectedIds.OrderBy(x => x), results.Select(r => r.MovieId).OrderBy(x => x));
        }

        [Fact]
        public async Task Search_ByMultipleGenres_ReturnsMoviesMatchingAnyGenre()
        {
            var genres = new List<string> { "Action", "Drama" };

            var expectedIds = await _context.MoviesGenresMap
                .Join(_context.Genres,
                    map => map.GenreId,
                    g => g.GenreId,
                    (map, g) => new { map.MovieId, g.GenreName })
                .Where(x => genres.Contains(x.GenreName))
                .Select(x => x.MovieId)
                .Distinct()
                .ToListAsync();

            var results = await _repo.SearchMoviesAsync(new MovieSearchDto { Genres = genres });

            Assert.Equal(expectedIds.OrderBy(x => x), results.Select(r => r.MovieId).OrderBy(x => x));
        }

        // -----------------------------------------------------------------------
        // Actor tests
        // -----------------------------------------------------------------------

        [Theory]
        [InlineData("Tom Hanks")]
        [InlineData("Emma Watson")]
        public async Task Search_ByActor_ReturnsOnlyMoviesWithThatActor(string actor)
        {
            var expectedIds = await _context.MoviesActorsMap
                .Join(_context.Actors,
                    map => map.ActorId,
                    a => a.ActorId,
                    (map, a) => new { map.MovieId, a.Name })
                .Where(x => x.Name == actor)
                .Select(x => x.MovieId)
                .Distinct()
                .ToListAsync();

            var results = await _repo.SearchMoviesAsync(new MovieSearchDto { Actors = new List<string> { actor } });

            Assert.Equal(expectedIds.OrderBy(x => x), results.Select(r => r.MovieId).OrderBy(x => x));
        }

        // -----------------------------------------------------------------------
        // Streaming service tests
        // -----------------------------------------------------------------------

        [Theory]
        [InlineData("Netflix")]
        [InlineData("Disney Plus")]
        [InlineData("HBO Max")]
        public async Task Search_ByStreamingService_ReturnsOnlyMatchingMovies(string service)
        {
            var expectedIds = await _context.StreamingLocations
                .Where(s => s.StreamingServiceName == service)
                .Select(s => s.MovieId)
                .Distinct()
                .ToListAsync();

            var results = await _repo.SearchMoviesAsync(new MovieSearchDto { StreamingServices = new List<string> { service } });

            Assert.Equal(expectedIds.OrderBy(x => x), results.Select(r => r.MovieId).OrderBy(x => x));
        }

        // -----------------------------------------------------------------------
        // Combined filter tests
        // -----------------------------------------------------------------------

        [Fact]
        public async Task Search_ByTitleAndGenre_ReturnsBothFiltersApplied()
        {
            var title = "a";
            var genre = "Action";

            var expectedIds = await _context.Movies
                .Where(m => m.Title.Contains(title))
                .Where(m => _context.MoviesGenresMap
                    .Join(_context.Genres,
                        map => map.GenreId,
                        g => g.GenreId,
                        (map, g) => new { map.MovieId, g.GenreName })
                    .Any(x => x.MovieId == m.MovieId && x.GenreName == genre))
                .Select(m => m.MovieId)
                .ToListAsync();

            var results = await _repo.SearchMoviesAsync(new MovieSearchDto
            {
                Title = title,
                Genres = new List<string> { genre }
            });

            Assert.Equal(expectedIds.OrderBy(x => x), results.Select(r => r.MovieId).OrderBy(x => x));
        }

        [Fact]
        public async Task Search_NoFilters_ReturnsAllMovies()
        {
            var expectedCount = await _context.Movies.CountAsync();
            var results = await _repo.SearchMoviesAsync(new MovieSearchDto());
            Assert.Equal(expectedCount, results.Count);
        }

        // -----------------------------------------------------------------------
        // DTO completeness tests (verifying the mapping is correct)
        // -----------------------------------------------------------------------

        [Fact]
        public async Task Search_ResultMovies_HaveGenresPopulated()
        {
            var results = await _repo.SearchMoviesAsync(new MovieSearchDto { Genres = new List<string> { "Action" } });
            Assert.All(results, m => Assert.Contains("Action", m.Genres));
        }

        [Fact]
        public async Task Search_ResultMovies_HaveActorsPopulated()
        {
            // Just verify actors list is not null — actual actors depend on data
            var results = await _repo.SearchMoviesAsync(new MovieSearchDto());
            Assert.All(results, m => Assert.NotNull(m.Actors));
        }

        [Fact]
        public async Task Search_ResultMovies_HaveStreamingLocationsPopulated()
        {
            var results = await _repo.SearchMoviesAsync(new MovieSearchDto());
            Assert.All(results, m => Assert.NotNull(m.StreamingLocations));
        }
    }
}
