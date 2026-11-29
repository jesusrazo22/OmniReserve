using OmniReserve.Domain.Entities;

namespace OmniReserve.Application.Common.Interfaces;

public interface IRoomRepository
{
    Task AddAsync(Room room);
    Task<Room?> GetByIdAsync(Guid id);

    Task<List<Room>> GetAllAsync(CancellationToken cancellationToken = default);
    
    // Nueva firma
    Task<Room?> SearchByNumberAsync(string roomNumber);

    Task<List<Room>> GetRoomsByTypeRawAsync(string roomType);
}
 

 