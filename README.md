# EventHub – Event Management System

Event management platform for XYZ Events Pvt Ltd, replacing manual Excel, email and Teams registrations.

## Features
- JWT authentication with three roles: Super Admin, Event Organiser, Participant
- Event creation, editing, publishing and capacity tracking
- Event booking and cancellation with booking history
- Role-based dashboards
- Event search, status filters and seat availability meter

## Tech Stack
ASP.NET Core MVC (.NET 10), Razor Views, Bootstrap, Entity Framework Core, SQLite, GitHub Actions, Azure

## Run Locally
```bash
cd EventManagementSystem.Web
dotnet restore
dotnet run
```

## Architecture
Controllers handle requests and use `ApplicationDbContext` (EF Core) to access SQLite.
JWT validates users, and role attributes protect role-specific routes.

## CI/CD
GitHub Actions (`.github/workflows/dotnet.yml`) restores and builds the project on every push.

## Deployment
Azure App Service (link to be added after deployment).