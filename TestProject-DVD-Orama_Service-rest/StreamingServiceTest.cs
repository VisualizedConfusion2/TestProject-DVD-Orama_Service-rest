using DVD_Orama_Services_rest.Data;
using DVD_Orama_Services_rest.Models.Entities;
using DVD_Orama_Services_rest.Repos;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace DVD_Orama_Tests
{
    public class StreamingServiceTests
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
                new StreamingLocation { StreamingServiceId = 1, StreamingServiceName = "Netflix", URL = "https://netflix.com", MovieId = 1 },
                new StreamingLocation { StreamingServiceId = 2, StreamingServiceName = "Netflix", URL = "https://netflix.com", MovieId = 2 },
                new StreamingLocation { StreamingServiceId = 3, StreamingServiceName = "HBO Max", URL = "https://hbomax.com", MovieId = 1 }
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
                new StreamingLocation { StreamingServiceName = "Netflix", URL = "https://netflix.com", MovieId = 1 },
                new StreamingLocation { StreamingServiceName = "Disney Plus", URL = "https://disneyplus.com", MovieId = 1 },
                new StreamingLocation { StreamingServiceName = "HBO Max", URL = "https://hbomax.com", MovieId = 1 }
            );
            await ctx.SaveChangesAsync();

            var repo = new StreamingServiceRepo(ctx);
            var result = await repo.GetAllStreamingServicesAsync();

            Assert.Equal(new List<string> { "Disney Plus", "HBO Max", "Netflix" }, result);
        }
    }
}
