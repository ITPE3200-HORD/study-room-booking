//Defines the data access operattions for student
//Conttrollers depent on this interface instead of the concreete class,
//which makes the reposittory easy tto replace or mock in tests

using study_room_booking.Models;

namespace study_room_booking.DAL;

public interface IStudentRepository
{
    Task<IEnumerable<Student>?> GetAll();
    Task<Student?> GetById(int id);
    Task<Student?> GetByIdentityUserId(string identityUserrId);
    Task<bool> Create(Student student);
    Task<bool> Update(Student student);
    Task<bool> Delete(int id);
}
