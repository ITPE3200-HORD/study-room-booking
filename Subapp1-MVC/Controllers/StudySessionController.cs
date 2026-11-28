using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using study_room_booking.DAL;
using study_room_booking.Models;
using study_room_booking.ViewModels;

namespace study_room_booking.Controllers;

//Handles editing, deleting, joining and leaving sttudy sessions.
[Authorize]
public class StudySessionController : Controller
{
    private readonly IStudySessionRepository _studySessionRepository;
    private readonly IStudentRepository _studentRepository;
    private readonly ILogger<StudySessionController> _logger;

    //Dependencies
    public StudySessionController(
        IStudySessionRepository studySessionRepository,
        IStudentRepository studentRepository,
        ILogger<StudySessionController> logger)
    {
        _studySessionRepository = studySessionRepository;
        _studentRepository = studentRepository;
        _logger = logger;
    }

    // GET: /StudySession/Table
    // Shows all study sessions for admins
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Table()
    {
        var sessions = await _studySessionRepository.GetAll();

        if (sessions == null)
        {
            _logger.LogError("[StudySessionController] Could not load sessions for the admin table.");
            return StatusCode(500, "Could not load study sessions.");
        }

        return View(sessions);
    }

    // GET: /StudySession/Update/5
    //Shows the update form pre-filled with the session's current values. Only the the owner can edit
    [HttpGet]
    [Authorize(Roles = "Admin,Student")]
    public async Task<IActionResult> Update(int id)
    {
        var session = await _studySessionRepository.GetById(id);

        if (session == null)
            return NotFound();
        //Only the student who owns the session or admin may edit it
        if (!User.IsInRole("Admin") && !IsOwner(session))
            return Forbid();

        var model = new StudySessionUpdateViewModel
        {
            Title = session.Title,
            Subject = session.Subject,
            MaxParticipants = session.MaxParticipants,
            IsOpen = session.IsOpen,
            StudySessionId = session.StudySessionId
        };

        return View(model);
    }

    // POST: /StudySession/Update/5
    //Validates and saved changes to a study session. Only the owner can update.
    [HttpPost]
    [Authorize(Roles = "Admin,Student")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(
        int id,
        StudySessionUpdateViewModel model)
    {
        model.StudySessionId = id; // Keep the route ID when redisplaying the form

        var session = await _studySessionRepository.GetById(id);

        if (session == null)
            return NotFound();

        if (!User.IsInRole("Admin") && !IsOwner(session))
            return Forbid();

        //the limit cannot be lowered below the number of people who have already joined
        if (ModelState.IsValid &&
            model.MaxParticipants < session.Participants.Count)
        {
            ModelState.AddModelError(
                nameof(model.MaxParticipants),
                $"The session already has {session.Participants.Count} participants.");
        }

        //the limit (of participant)  cannot exceed the capacity of the booked rom
        if (ModelState.IsValid &&
            session.Booking.Room != null &&
            model.MaxParticipants > session.Booking.Room.Capacity)
        {
            ModelState.AddModelError(
                nameof(model.MaxParticipants),
                $"The room only has room for {session.Booking.Room.Capacity} people.");
        }

        if (!ModelState.IsValid)
            return View(model);

        //Apply changes. Emptty subjects are stored as null.
        session.Title = model.Title.Trim();
        session.Subject = string.IsNullOrWhiteSpace(model.Subject)
            ? null
            : model.Subject.Trim();
        session.MaxParticipants = model.MaxParticipants;
        session.IsOpen = model.IsOpen;

        if (!await _studySessionRepository.Update(session))
        {
            _logger.LogError(
                "[StudySessionController] Failed to update session {SessionId}",
                id);

            ModelState.AddModelError("", "Could not update the study session.");
            return View(model);
        }

        if (User.IsInRole("Admin"))
        {
            return RedirectToAction(nameof(Table));
        }

        return RedirectToAction("MyPage", "MyPage");
    }

    // POST: /StudySession/Delete/5
    //Deletes a study session. Only the owner can delete it.
    [HttpPost]
    [Authorize(Roles = "Admin,Student")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var session = await _studySessionRepository.GetById(id);

        if (session == null)
            return NotFound();

        if (!User.IsInRole("Admin") && !IsOwner(session))
            return Forbid();

        if (!await _studySessionRepository.Delete(id))
        {
            _logger.LogError(
                "[StudySessionController] Failed to delete session {SessionId}",
                id);

            return StatusCode(500, "Could not delete the study session.");
        }

        if (User.IsInRole("Admin"))
        {
            return RedirectToAction(nameof(Table));
        }

        return RedirectToAction("MyPage", "MyPage");
    }

    //checks wether the logged-in user is thee student who made tthe booking 
    private bool IsOwner(StudySession session)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        return userId != null &&
               session.Booking.Student?.IdentityUserId == userId;
    }

    // POST: /StudySession/Join/5
    //Adds the logged-in student as a participant if the session allows it.
    [HttpPost]
    [Authorize(Roles = "Student")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Join(int id)
    {
        var session = await _studySessionRepository.GetById(id);
        if (session == null)
            return NotFound();

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var student = userId == null
            ? null
            : await _studentRepository.GetByIdentityUserId(userId);

        //Joining requires a student profile
        if (student == null)
        {
            TempData["ErrorMessage"] = "You need a student profile to join.";
            return RedirectToAction("Index", "Home");
        }

        //check the joining rules in order.
        string? error = null;

        if (!session.IsOpen)
            error = "This study session is closed.";
        else if (session.Booking.StartTime <= DateTime.Now)
            error = "This study session has already started.";
        else if (session.Participants.Any(p => p.StudentId == student.StudentId))
            error = "You have already joined this study session.";
        else if (session.Participants.Count >= session.MaxParticipants)
            error = "This study session is full.";

        if (error != null)
        {
            TempData["ErrorMessage"] = error;
            return RedirectToAction("Index", "Home");
        }

        //All checks passed: add the student as a participant.
        var added = await _studySessionRepository.AddParticipant(
            new SessionParticipant
            {
                StudySessionId = id,
                StudentId = student.StudentId
            });

        if (!added)
        {
            TempData["ErrorMessage"] = "Could not join the study session.";
            return RedirectToAction("Index", "Home");
        }

        TempData["SuccessMessage"] = "You joined the study session.";
        return RedirectToAction("Index", "Home");
    }

    // POST: /StudySession/Leave/5
    //Removed the logged-in sttudent from a session they have joined. The owner cannot leave.
    [HttpPost]
    [Authorize(Roles = "Student")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Leave(int id)
    {
        var session = await _studySessionRepository.GetById(id);

        if (session == null)
            return NotFound();

        //Find the student prrofile for the logged-in user (null if there is none)
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var student = userId == null
            ? null
            : await _studentRepository.GetByIdentityUserId(userId);

        //User mutt be a participant to leave
        if (student == null ||
            !session.Participants.Any(p => p.StudentId == student.StudentId))
        {
            TempData["ErrorMessage"] = "You are not a participant in this study session.";
            return RedirectToAction("MyPage", "MyPage");
        }

        //if owner wantt tto leave the session, session must be deleted
        if (IsOwner(session))
        {
            TempData["ErrorMessage"] = "You own this session. Delete it instead of leaving.";
            return RedirectToAction("MyPage", "MyPage");
        }

        if (!await _studySessionRepository.RemoveParticipant(id, student.StudentId))
        {
            _logger.LogError(
                "[StudySessionController] Student {StudentId} could not leave session {SessionId}",
                student.StudentId,
                id);

            TempData["ErrorMessage"] = "Could not leave the study session.";
            return RedirectToAction("MyPage", "MyPage");
        }

        _logger.LogInformation(
            "[StudySessionController] Student {StudentId} left session {SessionId}",
            student.StudentId,
            id);

        TempData["SuccessMessage"] = "You left the study session.";
        return RedirectToAction("MyPage", "MyPage");
    }
}