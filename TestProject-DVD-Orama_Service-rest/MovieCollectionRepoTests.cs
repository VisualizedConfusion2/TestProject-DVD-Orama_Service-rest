using DVD_Orama_Services_rest.Data;
using DVD_Orama_Services_rest.Models.DTOs;
using DVD_Orama_Services_rest.Models.Entities;
using DVD_Orama_Services_rest.Repos;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace DVD_Orama_Tests
{
    public class MovieCollectionRepoTests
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

        private async Task SeedOwnership(AppDbContext ctx, int userId, int collectionId, string name = "My Collection")
        {
            ctx.MovieCollections.Add(new MovieCollection
            {
                Id       = collectionId,
                Name     = name,
                IsPublic = false
            });
            ctx.UserMovieCollectionMap.Add(new UserMovieCollectionMap
            {
                UserId            = userId,
                MovieCollectionId = collectionId,
                RoleId            = 1
            });
            await ctx.SaveChangesAsync();
        }

        // -----------------------------------------------------------------------
        // GetAllCollectionsAsync
        // -----------------------------------------------------------------------

        [Fact]
        public async Task GetAllCollectionsAsync_ReturnsCollections_ForUser()
        {
            using var ctx = CreateInMemoryContext(nameof(GetAllCollectionsAsync_ReturnsCollections_ForUser));
            await SeedOwnership(ctx, userId: 1, collectionId: 1, "Classics");
            await SeedOwnership(ctx, userId: 1, collectionId: 2, "Horror");

            var repo   = new MovieCollectionRepo(ctx);
            var result = await repo.GetAllCollectionsAsync(1);

            Assert.Equal(2, result.Count);
        }

        [Fact]
        public async Task GetAllCollectionsAsync_ReturnsEmpty_ForUnknownUser()
        {
            using var ctx = CreateInMemoryContext(nameof(GetAllCollectionsAsync_ReturnsEmpty_ForUnknownUser));
            await SeedOwnership(ctx, userId: 1, collectionId: 1);

            var repo   = new MovieCollectionRepo(ctx);
            var result = await repo.GetAllCollectionsAsync(999);

            Assert.Empty(result);
        }

        // -----------------------------------------------------------------------
        // GetCollectionByIdAsync
        // -----------------------------------------------------------------------

        [Fact]
        public async Task GetCollectionByIdAsync_ReturnsNull_WhenUserDoesNotOwn()
        {
            using var ctx = CreateInMemoryContext(nameof(GetCollectionByIdAsync_ReturnsNull_WhenUserDoesNotOwn));
            await SeedOwnership(ctx, userId: 1, collectionId: 1);

            var repo   = new MovieCollectionRepo(ctx);
            var result = await repo.GetCollectionByIdAsync(userId: 2, collectionId: 1);

            Assert.Null(result);
        }

        [Fact]
        public async Task GetCollectionByIdAsync_ReturnsCollection_WhenOwned()
        {
            using var ctx = CreateInMemoryContext(nameof(GetCollectionByIdAsync_ReturnsCollection_WhenOwned));
            await SeedOwnership(ctx, userId: 1, collectionId: 1, "Favorites");

            var repo   = new MovieCollectionRepo(ctx);
            var result = await repo.GetCollectionByIdAsync(userId: 1, collectionId: 1);

            Assert.NotNull(result);
            Assert.Equal("Favorites", result!.Name);
        }

        // -----------------------------------------------------------------------
        // CreateCollectionAsync
        // -----------------------------------------------------------------------

        [Fact]
        public async Task CreateCollectionAsync_CreatesCollection_AndOwnershipMap()
        {
            using var ctx = CreateInMemoryContext(nameof(CreateCollectionAsync_CreatesCollection_AndOwnershipMap));

            var repo = new MovieCollectionRepo(ctx);
            var id   = await repo.CreateCollectionAsync(userId: 1,
                new CreateMovieCollectionDto { Name = "New", IsPublic = false });

            Assert.True(id > 0);
            Assert.Single(ctx.MovieCollections);
            Assert.Single(ctx.UserMovieCollectionMap);

            var map = ctx.UserMovieCollectionMap.First();
            Assert.Equal(1, map.UserId);
            Assert.Equal(1, map.RoleId); // Owner role
        }

        // -----------------------------------------------------------------------
        // UpdateCollectionAsync
        // -----------------------------------------------------------------------

        [Fact]
        public async Task UpdateCollectionAsync_ReturnsFalse_WhenNotOwned()
        {
            using var ctx = CreateInMemoryContext(nameof(UpdateCollectionAsync_ReturnsFalse_WhenNotOwned));
            await SeedOwnership(ctx, userId: 1, collectionId: 1);

            var repo   = new MovieCollectionRepo(ctx);
            var result = await repo.UpdateCollectionAsync(userId: 2, collectionId: 1,
                new CreateMovieCollectionDto { Name = "Hacked" });

            Assert.False(result);
        }

        [Fact]
        public async Task UpdateCollectionAsync_UpdatesNameAndVisibility_WhenOwned()
        {
            using var ctx = CreateInMemoryContext(nameof(UpdateCollectionAsync_UpdatesNameAndVisibility_WhenOwned));
            await SeedOwnership(ctx, userId: 1, collectionId: 1, "Old");

            var repo   = new MovieCollectionRepo(ctx);
            var result = await repo.UpdateCollectionAsync(userId: 1, collectionId: 1,
                new CreateMovieCollectionDto { Name = "Updated", IsPublic = true });

            Assert.True(result);
            var col = ctx.MovieCollections.Find(1)!;
            Assert.Equal("Updated", col.Name);
            Assert.True(col.IsPublic);
        }

        // -----------------------------------------------------------------------
        // DeleteCollectionAsync
        // -----------------------------------------------------------------------

        [Fact]
        public async Task DeleteCollectionAsync_ReturnsFalse_WhenNotOwned()
        {
            using var ctx = CreateInMemoryContext(nameof(DeleteCollectionAsync_ReturnsFalse_WhenNotOwned));
            await SeedOwnership(ctx, userId: 1, collectionId: 1);

            var repo   = new MovieCollectionRepo(ctx);
            var result = await repo.DeleteCollectionAsync(userId: 2, collectionId: 1);

            Assert.False(result);
        }

        [Fact]
        public async Task DeleteCollectionAsync_RemovesCollectionAndMap_WhenOwned()
        {
            using var ctx = CreateInMemoryContext(nameof(DeleteCollectionAsync_RemovesCollectionAndMap_WhenOwned));
            await SeedOwnership(ctx, userId: 1, collectionId: 1);

            var repo   = new MovieCollectionRepo(ctx);
            var result = await repo.DeleteCollectionAsync(userId: 1, collectionId: 1);

            Assert.True(result);
            Assert.Empty(ctx.MovieCollections);
            Assert.Empty(ctx.UserMovieCollectionMap);
        }

        // -----------------------------------------------------------------------
        // AddMovieToCollectionAsync
        // -----------------------------------------------------------------------

        [Fact]
        public async Task AddMovieToCollectionAsync_ReturnsFalse_WhenNotOwned()
        {
            using var ctx = CreateInMemoryContext(nameof(AddMovieToCollectionAsync_ReturnsFalse_WhenNotOwned));
            await SeedOwnership(ctx, userId: 1, collectionId: 1);

            var repo   = new MovieCollectionRepo(ctx);
            var result = await repo.AddMovieToCollectionAsync(userId: 2, collectionId: 1, movieId: 10);

            Assert.False(result);
        }

        [Fact]
        public async Task AddMovieToCollectionAsync_AddsMovie_WhenOwned()
        {
            using var ctx = CreateInMemoryContext(nameof(AddMovieToCollectionAsync_AddsMovie_WhenOwned));
            await SeedOwnership(ctx, userId: 1, collectionId: 1);

            var repo   = new MovieCollectionRepo(ctx);
            var result = await repo.AddMovieToCollectionAsync(userId: 1, collectionId: 1, movieId: 10);

            Assert.True(result);
            Assert.Single(ctx.MovieCollectionsMoviesMap);
        }

        [Fact]
        public async Task AddMovieToCollectionAsync_ReturnsFalse_WhenMovieAlreadyInCollection()
        {
            using var ctx = CreateInMemoryContext(nameof(AddMovieToCollectionAsync_ReturnsFalse_WhenMovieAlreadyInCollection));
            await SeedOwnership(ctx, userId: 1, collectionId: 1);
            ctx.MovieCollectionsMoviesMap.Add(new MovieCollectionsMoviesMap
                { MovieCollectionId = 1, MovieId = 10 });
            await ctx.SaveChangesAsync();

            var repo   = new MovieCollectionRepo(ctx);
            var result = await repo.AddMovieToCollectionAsync(userId: 1, collectionId: 1, movieId: 10);

            Assert.False(result);
        }

        // -----------------------------------------------------------------------
        // RemoveMovieFromCollectionAsync
        // -----------------------------------------------------------------------

        [Fact]
        public async Task RemoveMovieFromCollectionAsync_ReturnsFalse_WhenNotOwned()
        {
            using var ctx = CreateInMemoryContext(nameof(RemoveMovieFromCollectionAsync_ReturnsFalse_WhenNotOwned));
            await SeedOwnership(ctx, userId: 1, collectionId: 1);

            var repo   = new MovieCollectionRepo(ctx);
            var result = await repo.RemoveMovieFromCollectionAsync(userId: 2, collectionId: 1, movieId: 10);

            Assert.False(result);
        }

        [Fact]
        public async Task RemoveMovieFromCollectionAsync_RemovesMovie_WhenOwned()
        {
            using var ctx = CreateInMemoryContext(nameof(RemoveMovieFromCollectionAsync_RemovesMovie_WhenOwned));
            await SeedOwnership(ctx, userId: 1, collectionId: 1);
            ctx.MovieCollectionsMoviesMap.Add(new MovieCollectionsMoviesMap
                { MovieCollectionId = 1, MovieId = 10 });
            await ctx.SaveChangesAsync();

            var repo   = new MovieCollectionRepo(ctx);
            var result = await repo.RemoveMovieFromCollectionAsync(userId: 1, collectionId: 1, movieId: 10);

            Assert.True(result);
            Assert.Empty(ctx.MovieCollectionsMoviesMap);
        }

        [Fact]
        public async Task RemoveMovieFromCollectionAsync_ReturnsFalse_WhenMovieNotInCollection()
        {
            using var ctx = CreateInMemoryContext(nameof(RemoveMovieFromCollectionAsync_ReturnsFalse_WhenMovieNotInCollection));
            await SeedOwnership(ctx, userId: 1, collectionId: 1);

            var repo   = new MovieCollectionRepo(ctx);
            var result = await repo.RemoveMovieFromCollectionAsync(userId: 1, collectionId: 1, movieId: 999);

            Assert.False(result);
        }
    }
}
