// Here we implement the Booking repository, 
// which handles all database access for bookings.
// Each method wraps the database call in try/catch, so errors are logged
// instead of crashing the application.

using Microsoft.EntityFrameworkCore;
using study_room_booking.Models;

namespace study_room_booking.DAL;

public class BookingRepository : IBookingRepository
{
    private readonly RoomDbContext _db;
    private readonly ILogger<BookingRepository> _logger;

    public BookingRepository(RoomDbContext db, ILogger<BookingRepository> logger)
    {
        _db = db;
        _logger = logger;
    }

    //Returns all booking or null if the database call failed
    public async Task<IEnumerable<Booking>?> GetAll()
    {
        try
        {
            // Include loads the related Room, so the room name can be shown in the table
            return await _db.Bookings.Include(b => b.Room).Include(b => b.Student).ToListAsync();
        }
        catch (Exception e)
        {
            _logger.LogError("[BookingRepository] GetAll() failed, error message: {e}", e.Message);
            return null;
        }
    }

    //Returrns a single booking with its room, student and study session or null if it doen't exist, or the datebase failed
    public async Task<Booking?> GetBookingById(int id)
    {
        try
        {
            return await _db.Bookings
                .Include(b => b.Room)
                .Include(b => b.Student)
                .Include(b => b.StudySession)
                .FirstOrDefaultAsync(b => b.BookingId == id);
        }
        catch (Exception e)
        {
            _logger.LogError("[BookingRepository] GetBookingById() failed for BookingId {id}, error message: {e}", id, e.Message);
            return null;
        }
    }

    //saves a new booking. Returns true on success, false if saving failed.
    public async Task<bool> Create(Booking booking)
    {
        try
        {
            _db.Bookings.Add(booking);
            await _db.SaveChangesAsync();
            return true;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "[BookingRepository] Create() failed for booking {@booking}", booking);
            return false;
        }
    }

    //Saves changes to an existing booking. Returns true on success, false if saving failed
    public async Task<bool> Update(Booking booking)
    {
        try
        {
            _db.Bookings.Update(booking);
            await _db.SaveChangesAsync();
            return true;
        }
        catch (Exception e)
        {
            _logger.LogError("[BookingRepository] Update() failed for booking {@booking}, error message: {e}", booking, e.Message);
            return false;
        }
    }

    //Deletes the booking with the given ID.
    public async Task<bool> Delete(int id)
    {
        try
        {
            var booking = await _db.Bookings.FindAsync(id);
            if (booking == null)
            {
                _logger.LogError("[BookingRepository] Booking not found for BookingId {id}", id);
                return false;
            }
            _db.Bookings.Remove(booking);
            await _db.SaveChangesAsync();
            return true;
        }
        catch (Exception e)
        {
            _logger.LogError("[BookingRepository] Delete() failed for BookingId {id}, error message: {e}", id, e.Message);
            return false;
        }
    }

    // Checks if the room is already booked in the given time period.
    // Excludes the booking itself, so updating a booking does not conflict with itself.
    public async Task<bool> IsOverlapping(Booking booking)
    {
        try
        {
            return await _db.Bookings.AnyAsync(b =>
                b.RoomId == booking.RoomId &&
                b.BookingId != booking.BookingId &&
                b.StartTime < booking.EndTime &&
                booking.StartTime < b.EndTime);
        }
        catch (Exception e)
        {
            _logger.LogError("[BookingRepository] IsOverlapping() failed for booking {@booking}, error message: {e}", booking, e.Message);
            // Treat errors as overlap, so we never accidentally double-book a room
            return true;
        }
    }

    // Checks if the user already has a booking in the given time period.
    // A user cannot be in two rooms at the same time.
    public async Task<bool> UserHasOverlappingBooking(Booking booking)
    {
        try
        {
            return await _db.Bookings.AnyAsync(b =>
                b.StudentId == booking.StudentId &&
                b.BookingId != booking.BookingId &&
                b.StartTime < booking.EndTime &&
                booking.StartTime < b.EndTime);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "[BookingRepository] UserHasOverlappingBooking() failed for student {StudentId}", booking.StudentId);
            // Treat errors as overlap, so we never accidentally allow a double booking
            return true;
        }
    }

    //Returns all booking that belong to the given Identity user or null if the database call failed.
    public async Task<IEnumerable<Booking>?> GetByUserId(string userId)
    {
        try
        {
            //Bookings are linked to the student, and the studen is linked to the Identity user, so we filter through Student.IdentityUserId
            return await _db.Bookings
                .Include(b => b.Room)
                .Include(b => b.Student)
                .Include(b => b.StudySession)
                .Where(b => b.Student!.IdentityUserId == userId)
                .ToListAsync();
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Failed to get bookings for user {UserId}.", userId);
            return null;
        }
    }
}