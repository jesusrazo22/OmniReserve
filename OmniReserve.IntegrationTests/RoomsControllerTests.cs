using System.Net;
using System.Text;
using System.Text.Json;
using Xunit;

namespace OmniReserve.IntegrationTests;

public class RoomsControllerTests : IClassFixture<OmniReserveWebApplicationFactory>
{
    private readonly HttpClient _client;

    public RoomsControllerTests(OmniReserveWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetRooms_ReturnsOk()
    {
        // Act
        var response = await _client.GetAsync("/api/rooms");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetRoomById_WhenRoomDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        var fakeId = Guid.NewGuid();

        // Act
        var response = await _client.GetAsync($"/api/rooms/{fakeId}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task CreateRoom_WithInvalidJson_ReturnsBadRequest()
    {
        // Arrange
        var badRequestPayload = new { RoomNumber = "", Type = 0, PricePerNight = -10 };
        var content = new StringContent(
            JsonSerializer.Serialize(badRequestPayload),
            Encoding.UTF8,
            "application/json");

        // Act
        var response = await _client.PostAsync("/api/rooms", content);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateRoom_ReturnsCreatedResponse()
    {
        // Arrange
        var newRoom = new
        {
            RoomNumber = "999",
            Type = 2, // RoomType.Suite
            PricePerNight = 500m
        };

        var content = new StringContent(
            JsonSerializer.Serialize(newRoom),
            Encoding.UTF8,
            "application/json");

        // Act
        var response = await _client.PostAsync("/api/rooms", content);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
    }
} 