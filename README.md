# XYZ Events - Event Management System

A full-stack event management web application built for **XYZ Events Pvt Ltd** using **ASP.NET Core 8**, **Entity Framework Core**, and **React (Vite + TypeScript)**.

The goal of this project is to replace manual Excel sheets, emails, and Teams messages with a proper web portal for managing events, seat capacity, waitlists, and attendance reports.

## Key Features

- **Role-Based Authentication (JWT + Refresh Tokens)**
  - `SuperAdmin`: manage users, assign roles, configure categories and app settings, view organization-wide reports.
  - `EventOrganiser`: create, edit, publish, and cancel events; view participant lists; mark attendance.
  - `Participant`: browse published events, register/cancel bookings, view booking history.
- **Capacity & Waitlist Handling**
  - Duplicate registrations for the same event are blocked.
  - When an event reaches full capacity, new registrations are placed on a waitlist with their queue position.
  - If a confirmed participant cancels, the first person on the waitlist is automatically promoted to Confirmed.
- **In-App Notifications & Reminders**
  - Users receive in-app notifications for booking confirmations, waitlist updates, promotions, and event cancellations.
  - A background worker checks for upcoming events and sends reminder notifications before the event starts.
- **Reports & Dashboard**
  - KPI summary cards, capacity vs. attendance bar chart, and CSV export.

## Tech Stack

- **Backend:** ASP.NET Core 8 Web API, EF Core 8, ASP.NET Identity, FluentValidation, xUnit
- **Frontend:** React 18, TypeScript, Vite, Tailwind CSS, TanStack Query, React Router, Recharts
- **Database:** SQLite (local development) / Azure SQL Server (production)
- **CI/CD & Cloud:** GitHub Actions, Azure App Service

## Project Structure

```text
backend/
  EventMgmt.sln
  src/
    EventMgmt.Domain/          # Entities, enums, domain exceptions
    EventMgmt.Application/     # DTOs, business services, validators
    EventMgmt.Infrastructure/  # DbContext, JWT, Identity, seeder, reminder job
    EventMgmt.API/             # Controllers, middleware, Swagger, /health
  tests/
    EventMgmt.UnitTests/       # xUnit tests for booking, waitlist & event logic
frontend/
  src/
    api/                       # Axios client & API functions
    components/                # Navbar, RoleGuard, StatusBadge
    context/                   # AuthContext
    pages/                     # Login, Register, Events, Bookings, Organiser & Admin pages
```

## Seeded Test Accounts

The database seeds these accounts on first startup for testing:

- **Super Admin:** `admin@xyzevents.com` / `Admin@123`
- **Event Organiser:** `organiser@xyzevents.com` / `Organiser@123`
- **Participant:** `participant@xyzevents.com` / `Participant@123`

## Running Locally

### Backend
```bash
dotnet restore backend/EventMgmt.sln
dotnet test backend/EventMgmt.sln
dotnet run --project backend/src/EventMgmt.API/EventMgmt.API.csproj
```
The API runs at `http://localhost:5050` (Swagger at `/swagger`, health check at `/health`).

### Frontend
```bash
cd frontend
npm install
npm run dev
```
Open `http://localhost:5173` in your browser.

## Azure Deployment

1. Create an **Azure SQL Database** and an **Azure App Service (.NET 8)**.
2. In App Service **Environment Variables**, add:
   - `ConnectionStrings__DefaultConnection` (your Azure SQL connection string)
   - `Jwt__Key` (a strong 32+ character secret key)
   - `Jwt__Issuer` = `EventMgmtAPI`
   - `Jwt__Audience` = `EventMgmtClient`
3. Download the App Service **Publish Profile** and add it to your GitHub repository secrets as `AZURE_WEBAPP_PUBLISH_PROFILE`.
4. Update `AZURE_WEBAPP_NAME` in `.github/workflows/cd-azure.yml` and push to `main`.
