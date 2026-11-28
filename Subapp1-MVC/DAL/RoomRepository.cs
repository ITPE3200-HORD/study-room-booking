// Here we implement the Room repository, which handles all database access for rooms.
// Each method wraps the database call in try/catch, so errors are logged
// instead of crashing the application.

using Microsoft.EntityFrameworkCore;
using study_room_booking.Models;

namespace study_room_booking.DAL;

public class RoomRepository : IRoomRepository
{
    private readonly RoomDbContext _db;
    private readonly ILogger<RoomRepository> _logger;

    //Inject dependencies
    public RoomRepository(RoomDbContext db, ILogger<RoomRepository> logger)
     {
         _db = db;
         _logger = logger;
     }

    //Returns all rooms, or null if the database call failed
    public async Task<IEnumerable<Room>?> GetAll()
    {
        try
        {
            return await _db.Rooms.ToListAsync();
        }
        catch (Exception e)
        {
            _logger.LogError("[RoomRepository] GetAll() failed, error message: {e}", e.Message);
            return null;
        }
    }

    //Returrn all rooms sorted by status and then room number (used on the home page) or null if the database call failed.
    public async Task<IEnumerable<Room>?> GetAllOrdered()
    {
        try
        {
            //AsNoTracking skips change tracking
            return await _db.Rooms
            .AsNoTracking()
            .OrderBy(room => room.Status)
            .ThenBy(Room => Room.RoomNumber)
            .ToListAsync();
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Failed tto get ordered rooms");
            return null;
        }
    }

    //returns rooms tthat are free in the given time period and fit the group size
    //roomType is optional
    public async Task <IEnumerable<Room>?> GetAvailableRooms(DateTime startTime, DateTime endTime, int groupSize, string? roomType)
    {
        try
        {
            return await _db.Rooms
            .AsNoTracking()
            .Where(room =>
            //room myst be open for booking
             room.Status == Room.Availability.Available && 
             //room must be big enough for the group
             room.Capacity >= groupSize && 
             //filtter on room ttype if one was chosen.
             (string.IsNullOrEmpty(roomType) || 
             room.RoomType == roomType) && 
             //Exclude rooms thatt have a booking overlapping the requestted period
             !_db.Bookings.Any(booking => 
                booking.RoomId == room.RoomId && 
                booking.StartTime < endTime &&
                startTime < booking.EndTime))
            //smallest suitble room first, so largge room are not wasted on small groups
            .OrderBy(room => room.Capacity)
            .ThenBy(room => room.RoomNumber)
            .ToListAsync(); 
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Failed to find available rooms for {Starttime} - {EndTime}", startTime, endTime);
            return null;
        }
    }

    //Return tthe room with the given ID.
    public async Task<Room?> GetRoomById(int id)
    {
        try
        {
            return await _db.Rooms.FindAsync(id);
        }
        catch (Exception e)
        {
            _logger.LogError("[RoomRepository] GetRoomById() failed for RoomId {id}, error message: {e}", id, e.Message);
            return null;
        }
    }

    //Saves a new room- Returns true on success, false if saving failed.
    public async Task<bool> Create(Room room)
    {
        try
        {
            _db.Rooms.Add(room);
            await _db.SaveChangesAsync();
            return true;
        }
        catch (Exception e)
        {
            _logger.LogError("[RoomRepository] Create() failed for room {@room}, error message: {e}", room, e.Message);
            return false;
        }
    }

    //Saves changes tto an existing room.
    public async Task<bool> Update(Room room)
    {
        try
        {
            _db.Rooms.Update(room);
            await _db.SaveChangesAsync();
            return true;
        }
        catch (Exception e)
        {
            _logger.LogError("[RoomRepository] Update() failed for room {@room}, error message: {e}", room, e.Message);
            return false;
        }
    }

    //Deletes the room with the given ID.
    public async Task<bool> Delete(int id)
    {
        try
        {
            var room = await _db.Rooms.FindAsync(id);
            if (room == null)
            {
                _logger.LogError("[RoomRepository] Room not found for RoomId {id}", id);
                return false;
            }
            _db.Rooms.Remove(room);
            await _db.SaveChangesAsync();
            return true;
        }
        catch (Exception e)
        {
            _logger.LogError("[RoomRepository] Delete() failed for RoomId {id}, error message: {e}", id, e.Message);
            return false;
        }
    }
}