using Microsoft.EntityFrameworkCore;
using study_room_booking.Models;

namespace study_room_booking.DAL;

//Implements IStudentReposittory and handles all dattabase access for students
//Most methods wrap the database call in try/catch, so errors are logged instead of crashin the application
public class StudentRepository : IStudentRepository
{
    private readonly RoomDbContext _db;
    private readonly ILogger<StudentRepository> _logger;

    //Dependencies are injected through the constructor
    public StudentRepository(
        RoomDbContext db,
        ILogger<StudentRepository> logger)
    {
        _db = db;
        _logger = logger;
    }

    //Returns all students with their Identity user or null if the database failed
    public async Task<IEnumerable<Student>?> GetAll()
    {
        try
        {
            //Include loads the related IdentityUser
            return await _db.Students
            .Include(student => student.IdentityUser)
            .ToListAsync();
        }
        catch (Exception e)
        {
            _logger.LogError("[StudentRepository] GetAll() failed, error message: {e}", e.Message);
            return null;
        }
    }

    //returns tthe student with the given ID or null if it does not exist or the database call failed.
    public async Task<Student?> GetById(int id)
    {
        try
        {
            return await _db.Students
            .Include(student => student.IdentityUser)
            .FirstOrDefaultAsync(student => student.StudentId == id);
        }
        catch (Exception e)
        {
            _logger.LogError("[StudentRepository] GetStudentById() failed for StudentId {id}, error message: {e}", id, e.Message);
            return null;
        }
    }

    //Saves a new student.
    public async Task<bool> Create(Student student)
    {
        try
        {
            _db.Students.Add(student);
            await _db.SaveChangesAsync();
            return true;
        }
        catch (Exception e)
        {
            _logger.LogError("[StudentRepository] Create() failed for student {@student}, error message: {e}", student, e.Message);
            return false;
        }
    }

    //Saves changes tto an existing student.
    public async Task<bool> Update(Student student)
    {
        try
        {
            _db.Students.Update(student);
            await _db.SaveChangesAsync();
            return true;
        }
        catch (Exception e)
        {
            _logger.LogError("[StudentRepository] Update() failed for student {@student}, error message: {e}", student, e.Message);
            return false;
        }
    }

    //Deletes the student with the given ID
    //Retturns false of the stident does not exist or the deletion failed
    public async Task<bool> Delete(int id)
    {
        try
        {
            var student = await _db.Students.FindAsync(id);
            if (student == null)
            {
                _logger.LogError("[StudentRepository] Student not found for StudentId {id}", id);
                return false;
            }
            _db.Students.Remove(student);
            await _db.SaveChangesAsync();
            return true;
        }
        catch (Exception e)
        {
            _logger.LogError("[StudentRepository] Delete() failed for StudentId {id}, error message: {e}", id, e.Message);
            return false;
        }
    }

    //Retturns the student linked to the given Identity user or null if there is none
    public async Task<Student?> GetByIdentityUserId(string identityUserId)
    {
        return await _db.Students
            .FirstOrDefaultAsync(s => s.IdentityUserId == identityUserId);
    }
}
