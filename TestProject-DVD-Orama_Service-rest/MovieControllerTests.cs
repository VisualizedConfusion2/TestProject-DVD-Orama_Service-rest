using DVD_Orama_Services_rest.Controllers;
using DVD_Orama_Services_rest.Models.DTOs;
using DVD_Orama_Services_rest.Repos.Interfaces;
using DVD_Orama_Services_rest.Services;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace DVD_Orama_Tests
{
    public class MovieControllerTests
    {
        private readonly Mock<IMovieRepo> _mockRepo;
        private readonly Mock<IMovieService> _mockService;
        private readonly MovieController _controller;

        public MovieControllerTests()
        {
            _mockRepo = new Mock<IMovieRepo>();
            _mockService = new Mock<IMovieService>();
            _controller = new MovieController(_mockRepo.Object, _mockService.Object);
        }

        [Fact]
        public async Task GetAllMovies_ReturnsOkResult_WithListOfMovies()
        {
            // Arrange
            var movies = new List<MovieDto>
            {
                new MovieDto { MovieId = 1, Title = "The Matrix", PublicationYear = 1999 },
                new MovieDto { MovieId = 2, Title = "Inception",  PublicationYear = 2010 }
            };
            _mockRepo.Setup(r => r.GetAllMoviesAsync()).ReturnsAsync(movies);

            // Act
            var result = await _controller.GetAllMovies();

            // Assert
            var ok = Assert.IsType<OkObjectResult>(result.Result);
            var returned = Assert.IsType<List<MovieDto>>(ok.Value);
            Assert.Equal(2, returned.Count);
        }

        [Fact]
        public async Task GetAllMovies_ReturnsOkResult_WithEmptyList()
        {
            // Arrange
            _mockRepo.Setup(r => r.GetAllMoviesAsync()).ReturnsAsync(new List<MovieDto>());

            // Act
            var result = await _controller.GetAllMovies();

            // Assert
            var ok = Assert.IsType<OkObjectResult>(result.Result);
            var returned = Assert.IsType<List<MovieDto>>(ok.Value);
            Assert.Empty(returned);
        }

        [Fact]
        public async Task GetAllMovies_CallsRepo_ExactlyOnce()
        {
            // Arrange
            _mockRepo.Setup(r => r.GetAllMoviesAsync()).ReturnsAsync(new List<MovieDto>());

            // Act
            await _controller.GetAllMovies();

            // Assert
            _mockRepo.Verify(r => r.GetAllMoviesAsync(), Times.Once);
        }

        [Fact]
        public async Task GetAllMovies_ReturnsMoviesWithCorrectTitles()
        {
            // Arrange
            var movies = new List<MovieDto>
            {
                new MovieDto { MovieId = 1, Title = "Interstellar" }
            };
            _mockRepo.Setup(r => r.GetAllMoviesAsync()).ReturnsAsync(movies);

            // Act
            var result = await _controller.GetAllMovies();

            // Assert
            var ok = Assert.IsType<OkObjectResult>(result.Result);
            var returned = Assert.IsType<List<MovieDto>>(ok.Value);
            Assert.Equal("Interstellar", returned[0].Title);
        }
    }
}
