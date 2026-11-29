# Sub-App 2: ASP.NET Core Web API + React SPA

Study room booking built as two separate applications: 
- **`api/`** - ASP.NET Core Web API that returns JSON. Controllers use repositories and DTOs, and data is stored with Entity Framework Core and SQLite.
- **`subapp2/`** - React + TypeScript single-page app (Vite) that renders the UI in the browser and calls the API through service modules. React Query caches the data and refetches it after changes. 

The two must run at the same time.

## Features
- **Guests:** see rooms and open study sessions.
- **Students:** search for available rooms, book a room and optionally open it as a study session, join sessions and leave sessions, and edit and delete their own bookings and sessions on My Page. 
- **Admins:** manage rooms, students, active bookings and study sessions. 

## Tech stack
**API:** ASP.NET Core Web API (.NET 10) - Entity Framework Core - SQLite - ASP.NET Core Identity (cookie authentication) - Serilog - Scalar (API docs)

**Frontend:** React - TypeScript - Vite - React Router - TanStack React Query - React Bootstrap

## Project structure
| Folder | Contents |
|---|---|
| `api/Controllers/` | Home, Booking, StudySession, MyPage, Room, Student, Account |
| `api/DAL/` | Repository interfaces and implementations, `DbSeeder` |
| `api/DTOs/` | Request and response DTOs, `DtoMapper` |
| `api/Models/` | Entities and `RoomDbContext` |
| `subapp2/src/<feature>/` | Pages and the service module that calls the API (e.g. `booking/BookingPage.tsx`, `booking/BookingService.ts`) |
| `subapp2/src/shared/` | `safeFetch`/`handleResponse`, route guards, navigation |
| `subapp2/src/types/` | TypeScript types that match the API DTOs |

## Step-by-step: run the app
You need two terminals: one for the API and one for the frontend.

**1. Check that the tools are installed** (.NET 10 or later, Node.js 20.19+ or 22.12+):
```bash
dotnet --version
```
```bash
node --version
```

### Terminal 1: start the API
**2. Go to the API folder** (from the repository root):
```bash
cd Subapp2-API-SPA/api
```

**3. Restore packages and build:**
```bash
dotnet build
```

**4. Run the API:**
```bash
dotnet run
```
The API runs at http://localhost:5234. On the first start it creates `RoomDatabase.db`, applies all migrations, and adds the test users and rooms. You do not need to run `dotnet ef database update`.

Interactive API documentation (Scalar) is available at http://localhost:5234/scalar/v1.

### Terminal 2: start the frontend
**5. Go to the frontend folder** (from the repository root):
```bash
cd Subapp2-API-SPA/subapp2
```

**6. Install the packages** (only the first time, or after `package.json` changes):
```bash
npm install
```

**7. Start the development server:**
```bash
npm run dev
```
The app opens at http://localhost:4000. The frontend finds the API through `VITE_API_URL` in `subapp2/.env.development`.

**8. Log in** with the admin or student user from `api/appsettings.Development.json`, or register a new student account.

Stop each part with `Ctrl + C` in its terminal.


## Other commands
Run from `Subapp2-API-SPA/subapp2`:

| Command | What it does |
|---|---|
| `npm run lint` | Checks the code with ESLint |
| `npm run build` | Lints and builds a production version to `dist/` |
| `npm run preview` | Serves the production build locally |

## Reset the database
Stop the API, delete the database file in `api/`, and start the API again. It is recreated with the seed data.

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
Run from `Subapp2-API-SPA/api`:
```bash
dotnet tool restore
```
```bash
dotnet ef migrations add <MigrationName>
```
The migration is applied automatically the next time the API starts.

## Troubleshooting
- **"Could not connect to the server"** in the app: the API is not running. Start it in terminal 1.
- **Port 4000 is already in use:** Vite will not choose another port (`strictPort`), so stop the other process first.
- **Logs:** the API writes warnings and errors to `api/Logs/`.