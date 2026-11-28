using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace study_room_booking.Models;

//The Entity Framework database contextt for the application
//It inherrrits from IdenttityDbContext, so the Identity tables live in the same database as our own tables
public class RoomDbContext : IdentityDbContext
{
    public RoomDbContext(DbContextOptions<RoomDbContext> options) : base (options)
    {
       
    }
    //"=null!" silences the nullable warning
    public DbSet<Room> Rooms { get; set; } = null!;
    public DbSet<Booking> Bookings { get; set; } = null!;
    public DbSet<Student> Students { get; set; } = null!;
    public DbSet<StudySession> StudySessions { get; set; } = null!;
    public DbSet<SessionParticipant> SessionParticipants { get; set; } = null!;

    //Configures the realtionships tthat EF Core cannott work out by converrtion alone

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {   
        //must be called firstt, otherwise tthe Identtity tables are not configured
        base.OnModelCreating(modelBuilder);

        //one-to-one booking: a booking has at mostt one study session
        //A sttudy session belongs to exactly one booking
        modelBuilder.Entity<Booking>()
            .HasOne(booking => booking.StudySession)
            .WithOne(studySession => studySession.Booking)
            .HasForeignKey<StudySession>(studySession => studySession.BookingId);
    }
}
