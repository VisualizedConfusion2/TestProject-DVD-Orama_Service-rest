using DVD_Orama_Services_rest.Data;
using DVD_Orama_Services_rest.Models;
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

        private async Task SeedUser(AppDbContext ctx, int userId, string firebaseUid)
        {
            if (!ctx.Users.Any(u => u.Id == userId))
            {
                ctx.Users.Add(new User { Id = userId, FirebaseUid = firebaseUid });
                await ctx.SaveChangesAsync();
            }
        }

        private async Task SeedOwnership(
            AppDbContext ctx,
            int userId,
            string firebaseUid,
            int collectionId,
            string name = "My Collection",
            int roleId = 1)
        {
            await SeedUser(ctx, userId, firebaseUid);

            ctx.MovieCollections.Add(new MovieCollection
            {
                Id = collectionId,
                Name = name,
                IsPublic = false
            });
            ctx.UserMovieCollectionMap.Add(new UserMovieCollectionMap
            {
                UserId = userId,
                MovieCollectionId = collectionId,
                RoleId = roleId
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
            await SeedOwnership(ctx, userId: 1, firebaseUid: "uid-1", collectionId: 1, "Classics");
            await SeedOwnership(ctx, userId: 1, firebaseUid: "uid-1", collectionId: 2, "Horror");

            var repo = new MovieCollectionRepo(ctx);
            var result = await repo.GetAllCollectionsAsync("uid-1");

            Assert.Equal(2, result.Count);
        }

        [Fact]
        public async Task GetAllCollectionsAsync_ReturnsEmpty_ForUnknownUser()
        {
            using var ctx = CreateInMemoryContext(nameof(GetAllCollectionsAsync_ReturnsEmpty_ForUnknownUser));
            await SeedOwnership(ctx, userId: 1, firebaseUid: "uid-1", collectionId: 1);
            await SeedUser(ctx, userId: 999, firebaseUid: "uid-unknown");

            var repo = new MovieCollectionRepo(ctx);
            var result = await repo.GetAllCollectionsAsync("uid-unknown");

            Assert.Empty(result);
        }

        // -----------------------------------------------------------------------
        // GetCollectionByIdAsync
        // -----------------------------------------------------------------------

        [Fact]
        public async Task GetCollectionByIdAsync_ReturnsNull_WhenUserDoesNotOwn()
        {
            using var ctx = CreateInMemoryContext(nameof(GetCollectionByIdAsync_ReturnsNull_WhenUserDoesNotOwn));
            await SeedOwnership(ctx, userId: 1, firebaseUid: "uid-1", collectionId: 1);
            await SeedUser(ctx, userId: 2, firebaseUid: "uid-2");

            var repo = new MovieCollectionRepo(ctx);
            var result = await repo.GetCollectionByIdAsync(firebaseUid: "uid-2", collectionId: 1);

            Assert.Null(result);
        }

        [Fact]
        public async Task GetCollectionByIdAsync_ReturnsCollection_WhenOwned()
        {
            using var ctx = CreateInMemoryContext(nameof(GetCollectionByIdAsync_ReturnsCollection_WhenOwned));
            await SeedOwnership(ctx, userId: 1, firebaseUid: "uid-1", collectionId: 1, "Favorites");

            var repo = new MovieCollectionRepo(ctx);
            var result = await repo.GetCollectionByIdAsync(firebaseUid: "uid-1", collectionId: 1);

            Assert.NotNull(result);
            Assert.Equal("Favorites", result!.Name);
        }

        [Fact]
        public async Task GetCollectionByIdAsync_ReturnsCollection_WhenPublic()
        {
            using var ctx = CreateInMemoryContext(nameof(GetCollectionByIdAsync_ReturnsCollection_WhenPublic));
            await SeedUser(ctx, userId: 1, firebaseUid: "uid-1");
            ctx.MovieCollections.Add(new MovieCollection { Id = 1, Name = "Public Picks", IsPublic = true });
            await ctx.SaveChangesAsync();
            await SeedUser(ctx, userId: 2, firebaseUid: "uid-2");

            var repo = new MovieCollectionRepo(ctx);
            var result = await repo.GetCollectionByIdAsync(firebaseUid: "uid-2", collectionId: 1);

            Assert.NotNull(result);
            Assert.Equal("Public Picks", result!.Name);
        }

        // -----------------------------------------------------------------------
        // CreateCollectionAsync
        // -----------------------------------------------------------------------

        [Fact]
        public async Task CreateCollectionAsync_CreatesCollection_AndOwnershipMap()
        {
            using var ctx = CreateInMemoryContext(nameof(CreateCollectionAsync_CreatesCollection_AndOwnershipMap));
            await SeedUser(ctx, userId: 1, firebaseUid: "uid-1");

            var repo = new MovieCollectionRepo(ctx);
            var id = await repo.CreateCollectionAsync(
                new CreateMovieCollectionDto { FirebaseUid = "uid-1", Name = "New", IsPublic = false });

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
            await SeedOwnership(ctx, userId: 1, firebaseUid: "uid-1", collectionId: 1);
            await SeedUser(ctx, userId: 2, firebaseUid: "uid-2");

            var repo = new MovieCollectionRepo(ctx);
            var result = await repo.UpdateCollectionAsync(
                firebaseUid: "uid-2", collectionId: 1,
                new UpdateMovieCollectionDto { Name = "Hacked" });

            Assert.False(result);
        }

        [Fact]
        public async Task UpdateCollectionAsync_ReturnsFalse_WhenViewer()
        {
            using var ctx = CreateInMemoryContext(nameof(UpdateCollectionAsync_ReturnsFalse_WhenViewer));
            await SeedOwnership(ctx, userId: 1, firebaseUid: "uid-1", collectionId: 1, roleId: 4);

            var repo = new MovieCollectionRepo(ctx);
            var result = await repo.UpdateCollectionAsync(
                firebaseUid: "uid-1", collectionId: 1,
                new UpdateMovieCollectionDto { Name = "Hacked" });

            Assert.False(result);
        }

        [Fact]
        public async Task UpdateCollectionAsync_UpdatesNameAndVisibility_WhenOwned()
        {
            using var ctx = CreateInMemoryContext(nameof(UpdateCollectionAsync_UpdatesNameAndVisibility_WhenOwned));
            await SeedOwnership(ctx, userId: 1, firebaseUid: "uid-1", collectionId: 1, "Old");

            var repo = new MovieCollectionRepo(ctx);
            var result = await repo.UpdateCollectionAsync(
                firebaseUid: "uid-1", collectionId: 1,
                new UpdateMovieCollectionDto { Name = "Updated", IsPublic = true });

            Assert.True(result);
            var col = ctx.MovieCollections.Find(1)!;
            Assert.Equal("Updated", col.Name);
            Assert.True(col.IsPublic);
        }

        [Fact]
        public async Task UpdateCollectionAsync_Succeeds_WhenCoOwner()
        {
            using var ctx = CreateInMemoryContext(nameof(UpdateCollectionAsync_Succeeds_WhenCoOwner));
            await SeedOwnership(ctx, userId: 1, firebaseUid: "uid-1", collectionId: 1, "Old", roleId: 2);

            var repo = new MovieCollectionRepo(ctx);
            var result = await repo.UpdateCollectionAsync(
                firebaseUid: "uid-1", collectionId: 1,
                new UpdateMovieCollectionDto { Name = "Co-Owner Updated", IsPublic = false });

            Assert.True(result);
            Assert.Equal("Co-Owner Updated", ctx.MovieCollections.Find(1)!.Name);
        }

        // -----------------------------------------------------------------------
        // DeleteCollectionAsync
        // -----------------------------------------------------------------------

        [Fact]
        public async Task DeleteCollectionAsync_ReturnsFalse_WhenNotOwned()
        {
            using var ctx = CreateInMemoryContext(nameof(DeleteCollectionAsync_ReturnsFalse_WhenNotOwned));
            await SeedOwnership(ctx, userId: 1, firebaseUid: "uid-1", collectionId: 1);
            await SeedUser(ctx, userId: 2, firebaseUid: "uid-2");

            var repo = new MovieCollectionRepo(ctx);
            var result = await repo.DeleteCollectionAsync(firebaseUid: "uid-2", collectionId: 1);

            Assert.False(result);
        }

        [Fact]
        public async Task DeleteCollectionAsync_ReturnsFalse_WhenCoOwner()
        {
            using var ctx = CreateInMemoryContext(nameof(DeleteCollectionAsync_ReturnsFalse_WhenCoOwner));
            await SeedOwnership(ctx, userId: 1, firebaseUid: "uid-1", collectionId: 1, roleId: 2);

            var repo = new MovieCollectionRepo(ctx);
            var result = await repo.DeleteCollectionAsync(firebaseUid: "uid-1", collectionId: 1);

            Assert.False(result);
        }

        [Fact]
        public async Task DeleteCollectionAsync_RemovesCollectionAndMap_WhenOwned()
        {
            using var ctx = CreateInMemoryContext(nameof(DeleteCollectionAsync_RemovesCollectionAndMap_WhenOwned));
            await SeedOwnership(ctx, userId: 1, firebaseUid: "uid-1", collectionId: 1);

            var repo = new MovieCollectionRepo(ctx);
            var result = await repo.DeleteCollectionAsync(firebaseUid: "uid-1", collectionId: 1);

            Assert.True(result);
            Assert.Empty(ctx.MovieCollections);
            Assert.Empty(ctx.UserMovieCollectionMap);
        }

        [Fact]
        public async Task DeleteCollectionAsync_AlsoRemovesMovieMappings_WhenOwned()
        {
            using var ctx = CreateInMemoryContext(nameof(DeleteCollectionAsync_AlsoRemovesMovieMappings_WhenOwned));
            await SeedOwnership(ctx, userId: 1, firebaseUid: "uid-1", collectionId: 1);
            ctx.MovieCollectionsMoviesMap.Add(new MovieCollectionsMoviesMap { MovieCollectionId = 1, MovieId = 10 });
            ctx.MovieCollectionsMoviesMap.Add(new MovieCollectionsMoviesMap { MovieCollectionId = 1, MovieId = 11 });
            await ctx.SaveChangesAsync();

            var repo = new MovieCollectionRepo(ctx);
            var result = await repo.DeleteCollectionAsync(firebaseUid: "uid-1", collectionId: 1);

            Assert.True(result);
            Assert.Empty(ctx.MovieCollectionsMoviesMap);
        }

        // -----------------------------------------------------------------------
        // AddMovieToCollectionAsync
        // -----------------------------------------------------------------------

        [Fact]
        public async Task AddMovieToCollectionAsync_ReturnsFalse_WhenNotOwned()
        {
            using var ctx = CreateInMemoryContext(nameof(AddMovieToCollectionAsync_ReturnsFalse_WhenNotOwned));
            await SeedOwnership(ctx, userId: 1, firebaseUid: "uid-1", collectionId: 1);
            await SeedUser(ctx, userId: 2, firebaseUid: "uid-2");

            var repo = new MovieCollectionRepo(ctx);
            var result = await repo.AddMovieToCollectionAsync(firebaseUid: "uid-2", collectionId: 1, movieId: 10);

            Assert.False(result);
        }

        [Fact]
        public async Task AddMovieToCollectionAsync_AddsMovie_WhenOwned()
        {
            using var ctx = CreateInMemoryContext(nameof(AddMovieToCollectionAsync_AddsMovie_WhenOwned));
            await SeedOwnership(ctx, userId: 1, firebaseUid: "uid-1", collectionId: 1);

            var repo = new MovieCollectionRepo(ctx);
            var result = await repo.AddMovieToCollectionAsync(firebaseUid: "uid-1", collectionId: 1, movieId: 10);

            Assert.True(result);
            Assert.Single(ctx.MovieCollectionsMoviesMap);
        }

        [Fact]
        public async Task AddMovieToCollectionAsync_ReturnsFalse_WhenMovieAlreadyInCollection()
        {
            using var ctx = CreateInMemoryContext(nameof(AddMovieToCollectionAsync_ReturnsFalse_WhenMovieAlreadyInCollection));
            await SeedOwnership(ctx, userId: 1, firebaseUid: "uid-1", collectionId: 1);
            ctx.MovieCollectionsMoviesMap.Add(new MovieCollectionsMoviesMap { MovieCollectionId = 1, MovieId = 10 });
            await ctx.SaveChangesAsync();

            var repo = new MovieCollectionRepo(ctx);
            var result = await repo.AddMovieToCollectionAsync(firebaseUid: "uid-1", collectionId: 1, movieId: 10);

            Assert.False(result);
        }

        // -----------------------------------------------------------------------
        // RemoveMovieFromCollectionAsync
        // -----------------------------------------------------------------------

        [Fact]
        public async Task RemoveMovieFromCollectionAsync_ReturnsFalse_WhenNotMember()
        {
            using var ctx = CreateInMemoryContext(nameof(RemoveMovieFromCollectionAsync_ReturnsFalse_WhenNotMember));
            await SeedOwnership(ctx, userId: 1, firebaseUid: "uid-1", collectionId: 1);
            await SeedUser(ctx, userId: 2, firebaseUid: "uid-2");

            var repo = new MovieCollectionRepo(ctx);
            var result = await repo.RemoveMovieFromCollectionAsync(firebaseUid: "uid-2", collectionId: 1, movieId: 10);

            Assert.False(result);
        }

        [Fact]
        public async Task RemoveMovieFromCollectionAsync_ReturnsFalse_WhenViewer()
        {
            using var ctx = CreateInMemoryContext(nameof(RemoveMovieFromCollectionAsync_ReturnsFalse_WhenViewer));
            await SeedOwnership(ctx, userId: 1, firebaseUid: "uid-1", collectionId: 1, roleId: 4);
            ctx.MovieCollectionsMoviesMap.Add(new MovieCollectionsMoviesMap { MovieCollectionId = 1, MovieId = 10 });
            await ctx.SaveChangesAsync();

            var repo = new MovieCollectionRepo(ctx);
            var result = await repo.RemoveMovieFromCollectionAsync(firebaseUid: "uid-1", collectionId: 1, movieId: 10);

            Assert.False(result);
        }

        [Fact]
        public async Task RemoveMovieFromCollectionAsync_RemovesMovie_WhenOwned()
        {
            using var ctx = CreateInMemoryContext(nameof(RemoveMovieFromCollectionAsync_RemovesMovie_WhenOwned));
            await SeedOwnership(ctx, userId: 1, firebaseUid: "uid-1", collectionId: 1);
            ctx.MovieCollectionsMoviesMap.Add(new MovieCollectionsMoviesMap { MovieCollectionId = 1, MovieId = 10 });
            await ctx.SaveChangesAsync();

            var repo = new MovieCollectionRepo(ctx);
            var result = await repo.RemoveMovieFromCollectionAsync(firebaseUid: "uid-1", collectionId: 1, movieId: 10);

            Assert.True(result);
            Assert.Empty(ctx.MovieCollectionsMoviesMap);
        }

        [Fact]
        public async Task RemoveMovieFromCollectionAsync_RemovesMovie_WhenAdmin()
        {
            using var ctx = CreateInMemoryContext(nameof(RemoveMovieFromCollectionAsync_RemovesMovie_WhenAdmin));
            await SeedOwnership(ctx, userId: 1, firebaseUid: "uid-1", collectionId: 1, roleId: 3);
            ctx.MovieCollectionsMoviesMap.Add(new MovieCollectionsMoviesMap { MovieCollectionId = 1, MovieId = 10 });
            await ctx.SaveChangesAsync();

            var repo = new MovieCollectionRepo(ctx);
            var result = await repo.RemoveMovieFromCollectionAsync(firebaseUid: "uid-1", collectionId: 1, movieId: 10);

            Assert.True(result);
            Assert.Empty(ctx.MovieCollectionsMoviesMap);
        }

        [Fact]
        public async Task RemoveMovieFromCollectionAsync_ReturnsFalse_WhenMovieNotInCollection()
        {
            using var ctx = CreateInMemoryContext(nameof(RemoveMovieFromCollectionAsync_ReturnsFalse_WhenMovieNotInCollection));
            await SeedOwnership(ctx, userId: 1, firebaseUid: "uid-1", collectionId: 1);

            var repo = new MovieCollectionRepo(ctx);
            var result = await repo.RemoveMovieFromCollectionAsync(firebaseUid: "uid-1", collectionId: 1, movieId: 999);

            Assert.False(result);
        }

        // -----------------------------------------------------------------------
        // InviteUserToCollectionAsync
        // -----------------------------------------------------------------------

        [Fact]
        public async Task InviteUserToCollectionAsync_ReturnsSuccess_WhenOwnerInvitesViewer()
        {
            using var ctx = CreateInMemoryContext(nameof(InviteUserToCollectionAsync_ReturnsSuccess_WhenOwnerInvitesViewer));
            await SeedOwnership(ctx, userId: 1, firebaseUid: "uid-1", collectionId: 1);
            await SeedUser(ctx, userId: 2, firebaseUid: "uid-2");

            var repo = new MovieCollectionRepo(ctx);
            var result = await repo.InviteUserToCollectionAsync("uid-1", collectionId: 1, targetUserId: 2, roleId: 4);

            Assert.Equal(InviteResult.Success, result);
            Assert.Equal(2, ctx.UserMovieCollectionMap.Count());
        }

        [Fact]
        public async Task InviteUserToCollectionAsync_ReturnsNotAuthorized_WhenNotMember()
        {
            using var ctx = CreateInMemoryContext(nameof(InviteUserToCollectionAsync_ReturnsNotAuthorized_WhenNotMember));
            await SeedOwnership(ctx, userId: 1, firebaseUid: "uid-1", collectionId: 1);
            await SeedUser(ctx, userId: 2, firebaseUid: "uid-2");
            await SeedUser(ctx, userId: 3, firebaseUid: "uid-3");

            var repo = new MovieCollectionRepo(ctx);
            var result = await repo.InviteUserToCollectionAsync("uid-2", collectionId: 1, targetUserId: 3, roleId: 4);

            Assert.Equal(InviteResult.NotAuthorized, result);
        }

        [Fact]
        public async Task InviteUserToCollectionAsync_ReturnsCannotAssignHigherRole_WhenAdminTriesToAssignAdmin()
        {
            using var ctx = CreateInMemoryContext(nameof(InviteUserToCollectionAsync_ReturnsCannotAssignHigherRole_WhenAdminTriesToAssignAdmin));
            await SeedOwnership(ctx, userId: 1, firebaseUid: "uid-1", collectionId: 1, roleId: 3); // Admin
            await SeedUser(ctx, userId: 2, firebaseUid: "uid-2");

            var repo = new MovieCollectionRepo(ctx);
            var result = await repo.InviteUserToCollectionAsync("uid-1", collectionId: 1, targetUserId: 2, roleId: 3);

            Assert.Equal(InviteResult.CannotAssignHigherRole, result);
        }

        [Fact]
        public async Task InviteUserToCollectionAsync_ReturnsSameRoleConflict_WhenTargetAlreadyHasSameRole()
        {
            using var ctx = CreateInMemoryContext(nameof(InviteUserToCollectionAsync_ReturnsSameRoleConflict_WhenTargetAlreadyHasSameRole));
            await SeedOwnership(ctx, userId: 1, firebaseUid: "uid-1", collectionId: 1);
            await SeedUser(ctx, userId: 2, firebaseUid: "uid-2");
            ctx.UserMovieCollectionMap.Add(new UserMovieCollectionMap { UserId = 2, MovieCollectionId = 1, RoleId = 4 });
            await ctx.SaveChangesAsync();

            var repo = new MovieCollectionRepo(ctx);
            var result = await repo.InviteUserToCollectionAsync("uid-1", collectionId: 1, targetUserId: 2, roleId: 4);

            Assert.Equal(InviteResult.SameRoleConflict, result);
        }

        [Fact]
        public async Task InviteUserToCollectionAsync_ReturnsUpdated_WhenTargetAlreadyHasDifferentRole()
        {
            using var ctx = CreateInMemoryContext(nameof(InviteUserToCollectionAsync_ReturnsUpdated_WhenTargetAlreadyHasDifferentRole));
            await SeedOwnership(ctx, userId: 1, firebaseUid: "uid-1", collectionId: 1);
            await SeedUser(ctx, userId: 2, firebaseUid: "uid-2");
            ctx.UserMovieCollectionMap.Add(new UserMovieCollectionMap { UserId = 2, MovieCollectionId = 1, RoleId = 3 });
            await ctx.SaveChangesAsync();

            var repo = new MovieCollectionRepo(ctx);
            var result = await repo.InviteUserToCollectionAsync("uid-1", collectionId: 1, targetUserId: 2, roleId: 4);

            Assert.Equal(InviteResult.Updated, result);
            Assert.Equal(4, ctx.UserMovieCollectionMap.First(m => m.UserId == 2).RoleId);
        }

        [Fact]
        public async Task InviteUserToCollectionAsync_ReturnsTargetNotFound_WhenTargetUserDoesNotExist()
        {
            using var ctx = CreateInMemoryContext(nameof(InviteUserToCollectionAsync_ReturnsTargetNotFound_WhenTargetUserDoesNotExist));
            await SeedOwnership(ctx, userId: 1, firebaseUid: "uid-1", collectionId: 1);

            var repo = new MovieCollectionRepo(ctx);
            var result = await repo.InviteUserToCollectionAsync("uid-1", collectionId: 1, targetUserId: 999, roleId: 4);

            Assert.Equal(InviteResult.TargetNotFound, result);
        }

        [Fact]
        public async Task InviteUserToCollectionAsync_ReturnsCollectionNotFound_WhenCollectionDoesNotExist()
        {
            using var ctx = CreateInMemoryContext(nameof(InviteUserToCollectionAsync_ReturnsCollectionNotFound_WhenCollectionDoesNotExist));
            await SeedUser(ctx, userId: 1, firebaseUid: "uid-1");

            var repo = new MovieCollectionRepo(ctx);
            var result = await repo.InviteUserToCollectionAsync("uid-1", collectionId: 999, targetUserId: 2, roleId: 4);

            Assert.Equal(InviteResult.CollectionNotFound, result);
        }
    }
}