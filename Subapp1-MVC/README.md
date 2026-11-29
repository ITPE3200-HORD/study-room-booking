# Sub-App 1: ASP.NET Core MVC

Study room booking built as a server-rendered MVC application. Controllers handle requests, use repositories to read and write data through Entity Framework Core, and return Razor views as HTML.

## Features
- **Guests:** see rooms and open study sessions on the home page.
- **Students:** search for available rooms, book a room and optionally open it as a study session, join and leave sessions, and see, edit and delete their own bookings and sessions on My Page. 
- **Admins:** manage rooms, students, bookings and study sessions. 

## Tech stack
ASP.NET Core MVC (.NET 10) - Razor views - Entity Framework Core - SQLite - ASP.NET Core Identity - Bootstrap

## Project structure
| Folder | Contents |
|---|---|
| `Controllers/` | Home, Booking, StudySession, MyPage, Room, Student, Account |
| `DAL/` | Repository interfaces and implementations, `DbSeeder` |
| `Models/` | Entities (Room, Booking, Student, StudySession, SessionParticipant) and `RoomDbContext` |
| `ViewModels/` | Strongly typed models for the views and forms |
| `Views/` | Razor views (`.cshtml`) and shared layout |
| `Migrations/` | EF Core migrations |

## Step-by-step: run the app

**1. Check that the .NET SDK is installed** (version 10 or later):
```bash
dotnet --version
```

**2. Go to the project folder** (from the repository root):
```bash
cd Subapp1-MVC
```

**3. Restore packages and build:**
```bash
dotnet build
```

**4. Run the app:**
```bash
dotnet run
```

**5. Open the app** at http://localhost:5068.

On the first start, the app creates `RoomDatabase.db`, applies all migrations, and adds the test users and rooms. You do not need to run `dotnet ef database update`.

**6. Log in** with the admin or student user from `appsettings.Development.json`, or register a new student account. 

Stop the app with `Ctrl + C`.

## Run the tests
From the repository root: 
```bash
cd Subapp1.Tests
```
```bash
dotnet test
```

## Reset the database
Stop the app, delete the database file, and start the app again. It is recreated with the seed data. 

macOS/Linux:
```bash
rm RoomDatabase.db
```
```bash
dotnet run
```

Windows (PowerShell):
```powershell
del RoomDatabase.db
```
```powershell
dotnet run
```

## Add a migration (only when you change the models)
```bash
dotnet tool restore
```
```bash
dotnet ef migrations add <MigrationName>
```
The migration is applied automatically the next time the app starts.