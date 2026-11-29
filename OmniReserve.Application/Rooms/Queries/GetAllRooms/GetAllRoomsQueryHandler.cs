using System.Text.Json;
using MediatR;
using Microsoft.Extensions.Caching.Distributed;
using OmniReserve.Application.Common.Interfaces;
using OmniReserve.Application.Rooms.Queries.GetRoomById;

namespace OmniReserve.Application.Rooms.Queries.GetAllRooms;

public class GetAllRoomsQueryHandler : IRequestHandler<GetAllRoomsQuery, List<RoomResponseDto>>
{
    private const string CacheKey = "rooms_catalog";

    private readonly IRoomRepository _roomRepository;
    private readonly IDistributedCache _cache;

    public GetAllRoomsQueryHandler(IRoomRepository roomRepository, IDistributedCache cache)
    {
        _roomRepository = roomRepository;
        _cache = cache;
    }

    public async Task<List<RoomResponseDto>> Handle(
        GetAllRoomsQuery request,
        CancellationToken cancellationToken)
    {
        // 1. Buscar en caché (Redis)
        var cachedRooms = await _cache.GetStringAsync(CacheKey, cancellationToken);

        if (!string.IsNullOrWhiteSpace(cachedRooms))
        {
            var deserializedRooms = JsonSerializer.Deserialize<List<RoomResponseDto>>(cachedRooms);
            if (deserializedRooms is not null)
            {
                return deserializedRooms;
            }
        }

        // 2. Si no hay caché (cache miss), consultar el repositorio
        var rooms = await _roomRepository.GetAllAsync(cancellationToken);

        // 3. Mapear entidades Room a RoomResponseDto
        var roomDtos = rooms
            .Select(room => new RoomResponseDto(
                room.Id,
                room.RoomNumber,
                room.Type.ToString(),
                room.PricePerNight,
                room.IsAvailable))
            .ToList();

        // 4. Guardar en caché con expiración de 5 minutos
        var cacheOptions = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
        };

        var serializedRooms = JsonSerializer.Serialize(roomDtos);
        await _cache.SetStringAsync(CacheKey, serializedRooms, cacheOptions, cancellationToken);

        // 5. Retornar resultado
        return roomDtos;
    }
}