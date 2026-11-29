using MediatR;

namespace OmniReserve.Application.Reservations.Queries.GetAllReservations;

public record GetAllReservationsQuery() : IRequest<List<ReservationDto>>;

public sealed record ReservationDto(
    Guid Id,
    Guid RoomId,
    Guid UserId,
    DateTime CheckInDate,
    DateTime CheckOutDate,
    decimal TotalPrice
);