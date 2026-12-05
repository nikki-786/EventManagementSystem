# EventHub – Event Management System

**A full-stack event management platform built for XYZ Events Pvt. Ltd.**

EventHub is designed to replace manual event registration and management using Excel, email, and Microsoft Teams. It provides a centralized platform for event creation, participant registration, ticket management, and attendee check-in.

**GitHub Repository:** https://github.com/nikki-786/EventManagementSystem

---

## Key Features

### 1. Authentication and Role Management
- Secure user authentication.
- Three roles: Super Admin, Event Organiser, and Participant.
- Role-based access control and dashboards.
- JWT authentication for API endpoints and cookie authentication for MVC sessions.

### 2. Event Management
- Create, edit, publish, and manage events.
- Track event capacity and booked seats.
- Upload custom event cover images.
- Support automatic, custom, or no cover image.
- Free and paid ticket categories with configurable prices.

### 3. Event Discovery and Booking
- Browse published events.
- Search events by title, description, and venue.
- Filter by date and ticket type.
- Sort events by date and ticket price.
- Register for events and cancel bookings.
- View booking history and ticket details.

### 4. QR Code Ticketing and Check-in
- Generate a unique ticket number for each booking.
- Generate QR codes for confirmed tickets.
- Scan tickets using an organiser's camera.
- Verify ticket validity before check-in.
- Prevent duplicate check-ins.
- Record check-in date and time.

### 5. Organiser Dashboard and Reports
- View event attendee details.
- Track confirmed and cancelled bookings.
- Monitor remaining seats.
- Track attendee check-in status.
- Search and filter attendee records.
- Export attendee information as CSV.

---

## Technology Stack

| Category | Technologies |
|---|---|
| Backend | C#, ASP.NET Core MVC (.NET 10) |
| Frontend | Razor Views, HTML, CSS, Bootstrap, JavaScript |
| Database | SQLite |
| ORM | Entity Framework Core |
| Authentication | JWT, Cookie Authentication |
| QR Code | QRCoder |
| QR Scanning | HTML5 QR Code |
| Version Control | Git, GitHub |
| CI/CD | GitHub Actions |
| Cloud Platform | Microsoft Azure (deployment planned) |

---

## Project Structure

```text
EventManagementSystem/
│
├── .github/
│   └── workflows/
│       └── dotnet.yml
│
├── EventManagementSystem.Web/
│   ├── Controllers/
│   ├── Data/
│   ├── Migrations/
│   ├── Models/
│   ├── Views/
│   ├── wwwroot/
│   ├── appsettings.json
│   └── Program.cs
│
└── README.md
```

---

## Getting Started

### Prerequisites
- .NET 10 SDK
- Git
- Visual Studio Code or Visual Studio

### Clone the repository

```bash
git clone https://github.com/nikki-786/EventManagementSystem.git
cd EventManagementSystem
```

### Restore dependencies

```bash
dotnet restore ./EventManagementSystem.Web
```

### Apply database migrations

```bash
dotnet ef database update --project ./EventManagementSystem.Web --startup-project ./EventManagementSystem.Web
```

If Entity Framework CLI is not installed:

```bash
dotnet tool install --global dotnet-ef
```

### Run the application

```bash
dotnet run --project ./EventManagementSystem.Web
```

Open the local URL displayed in the terminal.

---

## Database

EventHub uses SQLite with Entity Framework Core.

Database schema changes are maintained through EF Core migrations in the `Migrations` directory.

---

## Architecture

The application follows the ASP.NET Core MVC architecture:

- **Models:** Represent application entities and view models.
- **Views:** Provide the user interface using Razor.
- **Controllers:** Handle application requests and business operations.
- **Data:** Contains the Entity Framework Core database context.
- **Migrations:** Track database schema changes.

---

## CI/CD

GitHub Actions is configured to restore and build the application when changes are pushed to the repository.

Workflow file:

`.github/workflows/dotnet.yml`

---

## Deployment

**Target platform:** Microsoft Azure App Service.

Deployment status and application URL will be added after successful cloud deployment.

---

## Future Enhancements
- Online payment gateway integration.
- Email notifications and booking confirmations.
- Advanced event analytics and reporting.
- Automated deployment to Azure.

---

## Author

**Nikita Sahu**

GitHub: https://github.com/nikki-786

Project: EventHub – Event Management System
