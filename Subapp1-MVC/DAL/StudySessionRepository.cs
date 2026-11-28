// Here we implement the StudySession repository,
// which handles all database access for study sessions and their participants.
// Each method wraps the database call in try/catch, so errors are logged
// instead of crashing the application.

using Microsoft.EntityFrameworkCore;
using study_room_booking.Models;

namespace study_room_booking.DAL;

public class StudySessionRepository : IStudySessionRepository
{
    private readonly RoomDbContext _db;
    private readonly ILogger<StudySessionRepository> _logger;

    //Dependencies are injected through the constructor
    public StudySessionRepository(RoomDbContext db, ILogger<StudySessionRepository> logger)
    {
        _db = db;
        _logger = logger;
    }
    // Returns all study sessions for the admin table, ordered by booking start time.
    // Includes the related booking, room, student owner, and participants.
    // Returns null if the database call fails.
    public async Task<IEnumerable<StudySession>?> GetAll()
    {
        try
        {
            return await _db.StudySessions
                .AsNoTracking()
                .Include(session => session.Booking)
                    .ThenInclude(booking => booking.Room)
                .Include(session => session.Booking)
                    .ThenInclude(booking => booking.Student)
                .Include(session => session.Participants)
                .OrderBy(session => session.Booking.StartTime)
                .ToListAsync();
        }
        catch (Exception e)
        {
            _logger.LogError(e, "[StudySessionRepository] GetAll() failed");
            return null;
        }
    }

    //Return study session that can currenttly be joined: open, not yet started and not full
    //Optionally filtered by a search text (title or subject) and by date
    //returns null if the database call failed
    public async Task<IEnumerable<StudySession>?> GetOpen(string? subject, DateTime? date)
    {
        try
        {
            //include loads the realtted data the view needs
            var query = _db.StudySessions
                .Include(session => session.Booking).ThenInclude(booking => booking.Room)
                .Include(session => session.Booking).ThenInclude(booking => booking.Student)
                .Include(session => session.Participants)
                    .ThenInclude(participant => participant.Student)
                .Where(session => session.IsOpen &&
                session.Booking.StartTime >= DateTime.Now &&
                session.Participants.Count < session.MaxParticipants);

            //optional filter: case-insensitive search in title and subject
            if (!string.IsNullOrWhiteSpace(subject))
            {
                var search = subject.Trim().ToLower();
                query = query.Where(session =>
                    session.Title.ToLower().Contains(search) ||
                    (session.Subject != null && session.Subject.ToLower().Contains(search)));
            }

            //optional filter: only sessions that sttart in the given day
            if (date.HasValue)
            {
                var day = date.Value.Date;
                query = query.Where(session =>
                    session.Booking.StartTime >= day && session.Booking.StartTime < day.AddDays(1));
            }
            //Soonest session first
            return await query.OrderBy(session => session.Booking.StartTime).ToListAsync();
        }
        catch (Exception e)
        {
            _logger.LogError(e, "[StudySessionRepository] GetOpen() failed");
            return null;
        }
    }
    //Returns the sessions the given student participates in, soonest first or null if the database call failed
    public async Task<IEnumerable<StudySession>?> GetForStudent(int studentId)
    {
        try
        {
            return await _db.StudySessions
                .AsNoTracking()
                .Include(session => session.Booking).ThenInclude(booking => booking.Room)
                .Include(session => session.Booking).ThenInclude(booking => booking.Student)
                .Include(session => session.Participants)
                .Where(session => session.Participants.Any(participant => participant.StudentId == studentId))
                .OrderBy(session => session.Booking.StartTime)
                .ToListAsync();
        }
        catch (Exception e)
        {
            _logger.LogError("[StudySessionRepository] GetForStudent() failed for StudentId {studentId}, error message: {e}", studentId, e.Message);
            return null;
        }
    }

    //Returns a single session with it booking, room, owner and participants or null if the call failed
    public async Task<StudySession?> GetById(int id)
    {
        try
        {
            return await _db.StudySessions
                    .Include(session => session.Booking).ThenInclude(booking => booking.Room)
                    .Include(session => session.Booking).ThenInclude(booking => booking.Student)
                    .Include(session => session.Participants)
                    .FirstOrDefaultAsync(session => session.StudySessionId == id);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "[StudySessionRepository] GetById() failed for StudySessionId {Id}", id);
            return null;
        }
    }

    //Saves a new study session. Returns true on success, false if saving failed.
    public async Task<bool> Create(StudySession studySession)
    {
        try
        {
            _db.StudySessions.Add(studySession);
            await _db.SaveChangesAsync();
            return true;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "[StudySessionRepository] Create() failed for booking {BookingId}", studySession.BookingId);
            return false;
        }
    }

    //Saves changes to an existing study session. Retturns true on success, false if saving failed
    public async Task<bool> Update(StudySession studySession)
    {
        try
        {
            _db.StudySessions.Update(studySession);
            await _db.SaveChangesAsync();
            return true;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "[StudySessionRepository] Update() failed for StudySessionId {Id}", studySession.StudySessionId);
            return false;
        }
    }

    //Deletes the study session with the given ID. 
    //Returns false if the session does not exist or the deletion failed
    public async Task<bool> Delete(int id)
    {
        try
        {
            //FindAsync lloks up the session by primary key
            var studySession = await _db.StudySessions.FindAsync(id);
            if (studySession == null)
            {
                _logger.LogWarning("[StudySessionRepository] Study session not found for StudySessionId {Id}", id);
                return false;
            }
            _db.StudySessions.Remove(studySession);
            await _db.SaveChangesAsync();
            return true;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "[StudySessionRepository] Delete() failed for StudySessionId {Id}", id);
            return false;
        }
    }

    //Checks if a study session already exist for the given booking
    // A booking can only have one study session (one-to-one)
    public async Task<bool> ExistsForBooking(int bookingId)
    {
        try
        {
            return await _db.StudySessions.AnyAsync(session => session.BookingId == bookingId);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "[StudySessionRepository] ExistsForBooking() failed for BookingId {BookingId}", bookingId);
            return true; // treat errors as "exists" so we never create duplicates
        }
    }

    //Adds a studentt as a participant in a session
    public async Task<bool> AddParticipant(SessionParticipant participant)
    {
        try
        {
            _db.SessionParticipants.Add(participant);
            await _db.SaveChangesAsync();
            return true;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "[StudySessionRepository] AddParticipant() failed for session {SessionId}, student {StudentId}",
                participant.StudySessionId, participant.StudentId);
            return false;
        }
    }

    //Removes a student from a session
    //Returns false if the participant does not exist or the deletin failed
    public async Task<bool> RemoveParticipant(int studySessionId, int studentId)
    {
        try
        {
            // SessionParticipant has a composite key (StudySessionId + StudentId), 
            // so FindAsync needs both values, in the same order as in [PrimaryKey(...)]
            var participant = await _db.SessionParticipants.FindAsync(studySessionId, studentId);
            if (participant == null)
            {
                _logger.LogWarning("[StudySessionRepository] Participant not found: session {SessionId}, student {StudentId}",
                    studySessionId, studentId);
                return false;
            }

            _db.SessionParticipants.Remove(participant);
            await _db.SaveChangesAsync();
            return true;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "[StudySessionRepository] RemoveParticipant() failed for session {SessionId}, student {StudentId}",
              studySessionId, studentId);
            return false;
        }
    }
}