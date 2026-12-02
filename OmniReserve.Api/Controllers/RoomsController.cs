using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using OmniReserve.Application.Rooms.Commands.CreateRoom;
using OmniReserve.Application.Rooms.Queries.GetAllRooms;
using OmniReserve.Application.Rooms.Queries.GetRoomById;

namespace OmniReserve.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[EnableRateLimiting("GlobalLimit")]
public class RoomsController : ControllerBase
{
    private readonly ISender _sender;

    public RoomsController(ISender sender)
    {
        _sender = sender;
    }

    /// <summary>
    /// Registra una nueva habitación en el sistema.
    /// </summary>
    /// <param name="command">Estructura de datos JSON con el Número, Tipo y Precio.</param>
    /// <returns>El identificador único de la habitación recién creada.</returns>
    /// <remarks>
    /// Ejemplo de cuerpo (body):
    ///
    ///     POST /api/rooms
    ///     {
    ///        "roomNumber": "202",
    ///        "type": 2,
    ///        "pricePerNight": 250.0
    ///     }
    ///
    /// </remarks>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> CreateRoom([FromBody] CreateRoomCommand command)
    {
        var roomId = await _sender.Send(command);

        return CreatedAtAction(nameof(GetRoom), new { id = roomId }, roomId);
    }

    /// <summary>
    /// Obtiene la lista completa de habitaciones del hotel.
    /// </summary>
    /// <param name="cancellationToken">Token de cancelación de la petición.</param>
    /// <returns>Una lista de habitaciones disponibles u ocupadas.</returns>
    [HttpGet]
    [ProducesResponseType(typeof(List<RoomResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> GetAllRooms(CancellationToken cancellationToken)
    {
        var query = new GetAllRoomsQuery();
        var result = await _sender.Send(query, cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Obtiene el detalle de una habitación por su identificador único.
    /// </summary>
    /// <param name="id">Identificador GUID de la habitación.</param>
    /// <returns>Los datos de la habitación solicitada.</returns>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(RoomResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> GetRoom(Guid id)
    {
        var query = new GetRoomByIdQuery { RoomId = id };

        var result = await _sender.Send(query);

        if (result is null)
            return NotFound();

        return Ok(result);
    }
}