using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniReserve.Application.Reservations.Commands.CreateReservation;
using OmniReserve.Application.Reservations.Queries.GetAllReservations;
using OmniReserve.Domain.Constants;

namespace OmniReserve.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize] // Bloqueo total: requiere un JWT válido
public class ReservationsController : ControllerBase
{
    private readonly IMediator _mediator;

    public ReservationsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost]
    public async Task<IActionResult> CreateReservation(
        [FromBody] CreateReservationRequest request,
        CancellationToken cancellationToken)
    {
        // 1. Extracción segura desde los claims del token (prevención de IDOR)
        var userIdClaim = HttpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrWhiteSpace(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized("Token inválido: no contiene un identificador de usuario válido.");
        }

        // 2. Orquestar el comando combinando el UserId autenticado con los datos de la petición
        var command = new CreateReservationCommand(
            RoomId: request.RoomId,
            UserId: userId,
            StartDate: request.StartDate,
            EndDate: request.EndDate);

        var reservationId = await _mediator.Send(command, cancellationToken);

        return Ok(reservationId);
    }

    [HttpGet("all")]
    [Authorize(Roles = Roles.Admin)] // Solo usuarios con el claim de rol Admin
    public async Task<IActionResult> GetAllReservations(CancellationToken cancellationToken)
    {
        var query = new GetAllReservationsQuery();
        var reservations = await _mediator.Send(query, cancellationToken);

        return Ok(reservations);
    }
}