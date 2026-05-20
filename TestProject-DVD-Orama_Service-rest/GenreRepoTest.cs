using DVD_Orama_Services_rest.Data;
using DVD_Orama_Services_rest.Models.Entities;
using DVD_Orama_Services_rest.Repos;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace DVD_Orama_Tests
{
    public class GenreRepoTests
    {
        private AppDbContext CreateInMemoryContext(string dbName)
        {
            var opts = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(dbName)
                .Options;
            return new AppDbContext(opts);
        }

        [Fact]
        public async Task GetAllGenresAsync_ReturnsAllGenres()
        {
            using var ctx = CreateInMemoryContext(nameof(GetAllGenresAsync_ReturnsAllGenres));
            ctx.Genres.AddRange(
                new Genre { GenreId = 1, GenreName = "Action" },
                new Genre { GenreId = 2, GenreName = "Drama" }
            );
            await ctx.SaveChangesAsync();

            var repo = new GenreRepo(ctx);
            var result = await repo.GetAllGenresAsync();

            Assert.Equal(2, result.Count);
        }

        [Fact]
        public async Task GetAllGenresAsync_ReturnsEmpty_WhenNoGenres()
        {
            using var ctx = CreateInMemoryContext(nameof(GetAllGenresAsync_ReturnsEmpty_WhenNoGenres));

            var repo = new GenreRepo(ctx);
            var result = await repo.GetAllGenresAsync();

            Assert.Empty(result);
        }

        [Fact]
        public async Task GetAllGenresAsync_MapsFieldsCorrectly()
        {
            using var ctx = CreateInMemoryContext(nameof(GetAllGenresAsync_MapsFieldsCorrectly));
            ctx.Genres.Add(new Genre { GenreId = 1, GenreName = "Action" });
            await ctx.SaveChangesAsync();

            var repo = new GenreRepo(ctx);
            var result = await repo.GetAllGenresAsync();

            var dto = result.Single();
            Assert.Equal(1, dto.Id);
            Assert.Equal("Action", dto.Name);
        }
    }

    public class StreamingServiceRepoTests
    {
        private AppDbContext CreateInMemoryContext(string dbName)
        {
            var opts = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(dbName)
                .Options;
            return new AppDbContext(opts);
        }

        [Fact]
        public async Task GetAllStreamingServicesAsync_ReturnsDistinctNames()
        {
            using var ctx = CreateInMemoryContext(nameof(GetAllStreamingServicesAsync_ReturnsDistinctNames));
            ctx.StreamingLocations.AddRange(
                new StreamingLocation { StreamingServiceName = "Netflix", URL = "https://netflix.com", MovieId = 1 },
                new StreamingLocation { StreamingServiceName = "Netflix", URL = "https://netflix.com", MovieId = 2 },
                new StreamingLocation { StreamingServiceName = "HBO Max", URL = "https://hbomax.com", MovieId = 1 }
            );
            await ctx.SaveChangesAsync();

            var repo = new StreamingServiceRepo(ctx);
            var result = await repo.GetAllStreamingServicesAsync();

            // Netflix appears twice in DB but should only appear once in result
            Assert.Equal(2, result.Count);
            Assert.Contains("Netflix", result);
            Assert.Contains("HBO Max", result);
        }

        [Fact]
        public async Task GetAllStreamingServicesAsync_ReturnsEmpty_WhenNoLocations()
        {
            using var ctx = CreateInMemoryContext(nameof(GetAllStreamingServicesAsync_ReturnsEmpty_WhenNoLocations));

            var repo = new StreamingServiceRepo(ctx);
            var result = await repo.GetAllStreamingServicesAsync();

            Assert.Empty(result);
        }

        [Fact]
        public async Task GetAllStreamingServicesAsync_ReturnsAlphabeticalOrder()
        {
            using var ctx = CreateInMemoryContext(nameof(GetAllStreamingServicesAsync_ReturnsAlphabeticalOrder));
            ctx.StreamingLocations.AddRange(
                new StreamingLocation { StreamingServiceId = 1, StreamingServiceName = "Netflix", URL = "https://netflix.com", MovieId = 1 },
                new StreamingLocation { StreamingServiceId = 2, StreamingServiceName = "Disney Plus", URL = "https://disneyplus.com", MovieId = 1 },
                new StreamingLocation { StreamingServiceId = 3, StreamingServiceName = "HBO Max", URL = "https://hbomax.com", MovieId = 1 }
            );
            await ctx.SaveChangesAsync();

            var repo = new StreamingServiceRepo(ctx);
            var result = await repo.GetAllStreamingServicesAsync();

            Assert.Equal(new List<string> { "Disney Plus", "HBO Max", "Netflix" }, result);
        }
    }
}
