using OmniReserve.Domain.Entities;

namespace OmniReserve.Application.Common.Interfaces;

public interface IReservationRepository
{
    Task<IEnumerable<Reservation>> GetAllAsync();
    Task<Reservation?> GetReservationWithDetailsAsync(Guid id);
    Task<bool> IsRoomAvailableAsync(Guid roomId, DateTime start, DateTime end);
    Task AddAsync(Reservation reservation);
}