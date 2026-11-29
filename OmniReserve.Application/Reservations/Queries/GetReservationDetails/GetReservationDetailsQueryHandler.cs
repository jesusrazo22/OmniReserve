using MediatR;
using OmniReserve.Application.Common.Interfaces;

namespace OmniReserve.Application.Reservations.Queries.GetReservationDetails;

public class GetReservationDetailsQueryHandler : IRequestHandler<GetReservationDetailsQuery, ReservationDetailsDto>
{
    private readonly IReservationRepository _reservationRepository;

    public GetReservationDetailsQueryHandler(IReservationRepository reservationRepository)
    {
        _reservationRepository = reservationRepository;
    }

    public async Task<ReservationDetailsDto> Handle(GetReservationDetailsQuery request, CancellationToken cancellationToken)
    {
        var reservation = await _reservationRepository.GetReservationWithDetailsAsync(request.ReservationId);

        if (reservation is null)
        {
            throw new Exception("Reservación no encontrada.");
        }

        if (reservation.User is null || reservation.Room is null)
        {
            throw new InvalidOperationException("La reservación no tiene usuario o habitación asociados.");
        }

        return new ReservationDetailsDto
        {
            Id = reservation.Id,
            UserEmail = reservation.User.Email.Value,
            RoomNumber = reservation.Room.RoomNumber
        };
    }
}