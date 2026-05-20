using DVD_Orama_Services_rest.Repos.Interfaces;
using DVD_Orama_Services_rest.Repos;
using DVD_Orama_Services_rest.Services;
using DVD_Orama_Services_rest.Models.DTOs;
using Moq;
using Xunit;

namespace DVD_Orama_Tests
{
    public class MovieServiceFuzzyTests
    {
        private readonly Mock<IMovieRepo> _mockRepo;
        private readonly MovieService _service;

        public MovieServiceFuzzyTests()
        {
            _mockRepo = new Mock<IMovieRepo>();
            _service = new MovieService(_mockRepo.Object);
        }

        private void SetupTitles(params string[] titles)
        {
            _mockRepo.Setup(r => r.GetAllTitlesAsync())
                .ReturnsAsync(titles.ToList());
        }

        // -----------------------------------------------------------------------
        // Basic fuzzy matching
        // -----------------------------------------------------------------------

        [Fact]
        public async Task GetFuzzyTitleSuggestionsAsync_ReturnsMatch_ForSlightTypo()
        {
            SetupTitles("Harry Potter", "Avatar", "Inception");

            var result = await _service.GetFuzzyTitleSuggestionsAsync("Hary Potter");

            Assert.Contains("Harry Potter", result);
        }

        [Fact]
        public async Task GetFuzzyTitleSuggestionsAsync_ReturnsEmpty_WhenNoCloseMatch()
        {
            SetupTitles("Harry Potter", "Avatar", "Inception");

            var result = await _service.GetFuzzyTitleSuggestionsAsync("xqzjklmnop");

            Assert.Empty(result);
        }

        [Fact]
        public async Task GetFuzzyTitleSuggestionsAsync_IsCaseInsensitive()
        {
            SetupTitles("Harry Potter");

            var result = await _service.GetFuzzyTitleSuggestionsAsync("harry potter");

            Assert.Contains("Harry Potter", result);
        }

        [Fact]
        public async Task GetFuzzyTitleSuggestionsAsync_ReturnsAtMostThreeSuggestions()
        {
            SetupTitles("Avater", "Avtar", "Avatr", "Avantar", "Avataur");

            var result = await _service.GetFuzzyTitleSuggestionsAsync("Avatar");

            Assert.True(result.Count <= 3);
        }

        [Fact]
        public async Task GetFuzzyTitleSuggestionsAsync_ReturnsBestMatchFirst()
        {
            SetupTitles("Harry Potter", "Hary Poter", "Harr Potter");

            var result = await _service.GetFuzzyTitleSuggestionsAsync("Harry Potter");

            Assert.Equal("Harry Potter", result.First());
        }

        [Fact]
        public async Task GetFuzzyTitleSuggestionsAsync_ReturnsEmpty_WhenNoTitlesInDb()
        {
            SetupTitles();

            var result = await _service.GetFuzzyTitleSuggestionsAsync("Harry Potter");

            Assert.Empty(result);
        }

        [Fact]
        public async Task GetFuzzyTitleSuggestionsAsync_DoesNotReturn_DistantMatches()
        {
            SetupTitles("Avatar", "Inception", "Interstellar");

            // "xyz" is far from all titles
            var result = await _service.GetFuzzyTitleSuggestionsAsync("xyz");

            Assert.Empty(result);
        }

        [Fact]
        public async Task GetFuzzyTitleSuggestionsAsync_CallsRepo_ExactlyOnce()
        {
            SetupTitles("Harry Potter");

            await _service.GetFuzzyTitleSuggestionsAsync("Hary Potter");

            _mockRepo.Verify(r => r.GetAllTitlesAsync(), Times.Once);
        }
    }
}