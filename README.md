# Study Room Booking

This tool helps students book study rooms and let other students join freely. The purpose is to simplify self-organised learning and prevent room booking conflicts on campus. 

The project contains two sub-applications with the same features, built with two different architectures: 

| Folder | Architecture | Runs on |
|---|---|---|
| [`Subapp1-MVC`](Subapp1-MVC/README.md) | ASP.NET Core MVC with Razor views (server-side rendering) | http://localhost:5068 |
| [`Subapp2-API-SPA`](Subapp2-API-SPA/README.md) | ASP.NET Core Web API + React single-page app | API: http://localhost:5234, frontend: http://localhost:4000 |
| `Subapp1.Tests` | xUnit tests for Sub-App 1 | – |

Both sub-applications use Entity Framework Core with SQLite and ASP.NET Core Identity (roles: Admin and Student).

## Requirements
- [.NET SDK 10](https://dotnet.microsoft.com/download)
- [Node.js](https://nodejs.org/) 20.19+ or 22.12+ (only for Sub-App 2)

See the README in each sub-application folder for step-by-step commands.

## Test users
An admin user and a student user are created automatically the first time each app starts. Their email and passwords are in `appsettings.Development.json` (`AdminUser` and `StudentUser`) in each app.