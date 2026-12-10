# Document Management System

A web application for uploading, approving and reporting on invoices and credit notes, with AI data extraction and financial insights.

## Status

In development.

- [x] React frontend and ASP.NET Core API connected
- [x] Database
- [ ] Login and roles
- [ ] Document upload
- [ ] AI data extraction
- [ ] Duplicate detection
- [ ] Three-stage approval workflow
- [ ] Notifications and audit trail
- [ ] Reports with PDF and Excel export
- [ ] AI insights
- [ ] Deployment

## Tech stack

| Area | Technology |
| --- | --- |
| Frontend | React, Vite, Bootstrap |
| Backend | C#, ASP.NET Core Web API, .NET 11 |
| Database and file storage (planned) | Supabase (PostgreSQL and Storage) |
| AI (planned) | Google Gemini |
| Hosting (planned) | Netlify (frontend), Render (backend) |

## Structure

```
backend/    ASP.NET Core Web API
frontend/   React application
```

The browser talks only to the React app and the API. Secrets stay on the server.

## Running locally

You need the .NET 11 SDK, Node.js (20.19+ or 22.12+) and Git.

### Backend

From the repository root:

```
dotnet run --project backend/DocumentManagement.Api --launch-profile http
```

The API runs at http://localhost:5100. Check it at http://localhost:5100/api/health.

### Frontend

In a second terminal:

```
cd frontend
cp .env.example .env
npm install
npm run dev
```

The site runs at http://localhost:5173.
