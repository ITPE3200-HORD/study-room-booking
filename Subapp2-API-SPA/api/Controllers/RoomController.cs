using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using study_room_booking.DAL;
using study_room_booking.DTOs;
using study_room_booking.Models;

namespace study_room_booking.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class RoomController : ControllerBase
{
    private readonly IRoomRepository _roomRepository;
    private readonly ILogger<RoomController> _logger;

    public RoomController(IRoomRepository roomRepository, ILogger<RoomController> logger)
    {
        _roomRepository = roomRepository;
        _logger = logger;
    }

    // GET: /api/Room
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var rooms = await _roomRepository.GetAll();
        if (rooms == null)
        {
            _logger.LogError("[RoomController] Failed to retrieve rooms from repository");
            return Problem("Rooms could not be retrieved.", statusCode: StatusCodes.Status500InternalServerError);
        }

        return Ok(rooms.Select(ToDto));
    }

    // GET: /api/Room/{id}
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var room = await _roomRepository.GetRoomById(id);
        if (room == null)
        {
            _logger.LogWarning("[RoomController] Room not found, RoomId: {RoomId}", id);
            return NotFound("Room not found.");
        }

        return Ok(ToDto(room));
    }

    // POST: /api/Room
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] RoomDto roomDto)
    {
        var room = FromDto(roomDto);
        var created = await _roomRepository.Create(room);
        if (!created)
        {
            _logger.LogError("[RoomController] Failed to create room: {RoomNumber}", room.RoomNumber);
            return Problem("Could not save the room. Please try again.", statusCode: StatusCodes.Status500InternalServerError);
        }

        _logger.LogInformation("[RoomController] Room created: {RoomId} {RoomNumber}", room.RoomId, room.RoomNumber);
        return CreatedAtAction(nameof(GetById), new { id = room.RoomId }, ToDto(room));
    }

    // PUT: /api/Room/{id}
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] RoomDto roomDto)
    {
        if (id != roomDto.RoomId)
        {
            return BadRequest("The route ID must match the room ID in the request body.");
        }

        var existingRoom = await _roomRepository.GetRoomById(id);
        if (existingRoom == null)
        {
            _logger.LogWarning("[RoomController] Room not found for update, RoomId: {RoomId}", id);
            return NotFound("Room not found.");
        }

        // Update the existing room instead of creating a new object,
        // because EF Core is already tracking a room with this id
        existingRoom.Location = roomDto.Location;
        existingRoom.RoomNumber = roomDto.RoomNumber;
        existingRoom.RoomType = roomDto.RoomType;
        existingRoom.Capacity = roomDto.Capacity;
        existingRoom.Status = (Room.Availability)roomDto.Status;

        var update = await _roomRepository.Update(existingRoom);
        if (!update)
        {
            _logger.LogError("[RoomController] Failed to update room: {RoomId} {RoomNumber}", id, existingRoom.RoomNumber);
            return Problem("Could not update the room. Please try again.", statusCode: StatusCodes.Status500InternalServerError);
        }

        _logger.LogInformation("[RoomController] Room updated: {RoomId} {RoomNumber}", id, existingRoom.RoomNumber);
        return NoContent();
    }

    // DELETE: /api/Room/{id}
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        // Checks that a room exists, so a failed deletion is not reported "not found"
        var room = await _roomRepository.GetRoomById(id);
        if (room == null)
        {
            _logger.LogWarning("[RoomController] Room not found for delete, RoomId: {RoomId}", id);
        return NotFound("Room not found.");
        }

        // The room exists, so false means the database operation failed
        if (!await _roomRepository.Delete(id))
        {
            _logger.LogError("[RoomController] Failed to delete room, RoomId: {RoomId}", id);
            return Problem("Could not delete the room.", statusCode: StatusCodes.Status500InternalServerError);
        }

        _logger.LogInformation("[RoomController] Room deleted, RoomId: {RoomId}", id);
        return NoContent();
    }

    private static RoomDto ToDto(Room room) => new()
    {
        RoomId = room.RoomId,
        Location = room.Location,
        RoomNumber = room.RoomNumber,
        RoomType = room.RoomType,
        Capacity = room.Capacity,
        Status = (RoomDto.Availability)room.Status
    };

    private static Room FromDto(RoomDto roomDto) => new()
    {
        RoomId = roomDto.RoomId,
        Location = roomDto.Location,
        RoomNumber = roomDto.RoomNumber,
        RoomType = roomDto.RoomType,
        Capacity = roomDto.Capacity,
        Status = (Room.Availability)roomDto.Status
    };
}
