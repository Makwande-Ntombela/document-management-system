# Countersign: Document Management System

Countersign is a web application for uploading invoices and credit notes, reading them with AI, approving them in three stages, and reporting on spend. It was built as an assessment project.

**Live site:** https://document-management-system-kkk7.netlify.app/login
**API health check:** https://document-management-api-3rbz.onrender.com/api/health

> The API runs on a free Render plan and goes to sleep when idle. The first request after a quiet period can take up to a minute. If the login page says it cannot reach the server, wait a minute and try again.

## Test logins

Every role has one test account. All five accounts use the same password.

| Role | Email | Password |
| --- | --- | --- |
| Admin | admin@dms.test | Doc123!@# |
| Reviewer | reviewer@dms.test | Doc123!@# |
| Manager | manager@dms.test | Doc123!@# |
| Finance | finance@dms.test | Doc123!@# |
| Viewer | viewer@dms.test | Doc123!@# |

Please use only made-up test documents. The AI provider is on a free tier, and Google may use free-tier data.

## What it does

- **Upload:** invoices and credit notes only, as PDF, JPG, PNG or TIFF, up to 10 MB. The file's real type is checked, not just its extension. Other documents and oversized files are rejected.
- **AI extraction:** Google Gemini reads the vendor, document number, date, subtotal, VAT and total. The extracted details are read-only. The uploader can click **Correct details** to change them, and every correction is logged. A complete reading can be submitted as it is.
- **Duplicate detection:** an exact copy of a file is refused. A document with the same vendor and number (formatting is ignored, so `INV-001` matches `inv 001`) or the same vendor and amount is accepted but flagged.
- **Three-stage approval:** Reviewer, then Manager, then Finance/Admin. Rejecting needs a reason. The uploader corrects the document and resubmits.
- **Separation of duties:** nobody approves more than one stage of the same document, including across resubmissions.
- **Admin override:** Admin can approve or reject any pending document at once. A reason is required, the override is logged, and the uploader and the approvers who were waiting are notified.
- **Notifications:** the next approver is told when a document needs them. The uploader is told when it is approved or rejected.
- **Audit trail:** every upload, correction, submission, approval, rejection and override records who did it, when, and any comment.
- **Reports:** filter by date, vendor, status and amount. Export to PDF and Excel. Credit notes count as negative amounts in every figure.
- **AI insights:** a separate page with charts, automatic checks, AI-written insights and recommendations.
- **User management:** Admin can create users, change roles, disable and enable accounts.

## Who can do what

| Action | Admin | Reviewer | Manager | Finance | Viewer |
| --- | :-: | :-: | :-: | :-: | :-: |
| Upload documents and submit their own | Yes | Yes | Yes | Yes | Yes |
| See submitted documents | Yes | Yes | Yes | Yes | Yes |
| See other people's drafts | Yes | No | No | No | No |
| Approve at Reviewer stage | No | Yes | No | No | No |
| Approve at Manager stage | No | No | Yes | No | No |
| Approve at Finance/Admin stage | Yes | No | No | Yes | No |
| Override the approval process | Yes | No | No | No | No |
| Reports and exports | Yes | No | Yes | Yes | No |
| AI Insights | Yes | No | Yes | Yes | No |
| Manage users | Yes | No | No | No | No |

Roles are enforced on the server. Hiding a menu item in the browser is never the only protection.

## Tech stack

| Area | Technology |
| --- | --- |
| Frontend | React, Vite, Bootstrap, React Router |
| Backend | C#, ASP.NET Core Web API on .NET 11 |
| Database | Supabase (PostgreSQL) through Entity Framework Core |
| File storage | Supabase Storage (private bucket) |
| Authentication | ASP.NET Core Identity with JWT bearer tokens |
| AI | Google Gemini (`Google.GenAI`) |
| Reports | QuestPDF (PDF), ClosedXML (Excel) |
| Image handling | Magick.NET |
| Hosting | Netlify (frontend), Render with Docker (backend) |

## How it fits together

```
Browser (React)  ->  ASP.NET Core API  ->  Supabase PostgreSQL
                          |            ->  Supabase Storage (files)
                          |            ->  Google Gemini (extraction, insights)
```

The browser only talks to the API. The database password, the Supabase secret key and the Gemini key live on the server and are never sent to the browser.

### AI models

- **Primary:** `gemini-3.5-flash-lite`
- **Backup:** `gemini-3.1-flash-lite`. If the primary fails or times out, the same request is retried on the backup. The model that answered is saved with each extraction.

The model names are settings (`Gemini:Model` and `Gemini:FallbackModel`), so they can be changed without editing code.

### Project structure

```
backend/DocumentManagement.Api/
  Controllers/   HTTP endpoints (Auth, Users, Documents, Approvals, Notifications, Reports, Audit, Dashboard, Health)
  Services/      Business rules: approval workflow, duplicate detection, extraction, reports, notifications, storage
  Models/        Database entities and enums
  Data/          Database context, migrations and test-user seeding
  DTOs/          Shapes of data sent to and from the API
frontend/src/
  pages/         Dashboard, Documents (with upload), Review, Approvals, Notifications, Reports, AI Insights, Users, Login
  components/    Layout, approval panel, activity timeline, charts, upload panel
  services/      api.js: all calls to the backend
```

### Main API endpoints

| Method and path | Purpose |
| --- | --- |
| `POST /api/auth/login` | Sign in and receive a token |
| `GET /api/documents`, `GET /api/documents/{id}` | List and open documents |
| `POST /api/documents` | Upload, check and read a document |
| `PUT /api/documents/{id}` | Correct extracted details |
| `POST /api/documents/{id}/extract` | Read again with AI |
| `POST /api/approvals/{id}/submit`, `/approve`, `/reject` | Approval workflow |
| `POST /api/approvals/{id}/override` | Admin override |
| `GET /api/reports`, `/pdf`, `/excel` | Reports and exports |
| `POST /api/reports/insights` | AI insights and recommendations |
| `GET /api/audit/{id}` | Activity history of a document |

## Running it locally

You need the .NET 11 SDK, Node.js (20.19+ or 22.12+), Git, and your own Supabase project and Gemini API key.

### 1. Clone

```
git clone https://github.com/Makwande-Ntombela/document-management-system.git
cd document-management-system
```

### 2. Backend secrets

Secrets are kept in .NET User Secrets, outside the repository. Run these from the repository root, replacing each `****` with your own value:

```
dotnet user-secrets init --project backend/DocumentManagement.Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "****" --project backend/DocumentManagement.Api
dotnet user-secrets set "Jwt:Key" "****" --project backend/DocumentManagement.Api
dotnet user-secrets set "Seed:Password" "****" --project backend/DocumentManagement.Api
dotnet user-secrets set "Supabase:Url" "****" --project backend/DocumentManagement.Api
dotnet user-secrets set "Supabase:SecretKey" "****" --project backend/DocumentManagement.Api
dotnet user-secrets set "Gemini:ApiKey" "****" --project backend/DocumentManagement.Api
```

- `Jwt:Key` must be a long random string (at least 32 characters).
- `Seed:Password` is the password given to the five test accounts when they are first created.
- In Supabase, create a **private** Storage bucket named `documents`.

### 3. Create the database

```
dotnet tool restore
dotnet ef database update --project backend/DocumentManagement.Api
```

### 4. Run the API

```
dotnet run --project backend/DocumentManagement.Api --launch-profile http
```

The API runs at http://localhost:5100. On start-up it creates the five roles and the five test accounts if they are missing. Check http://localhost:5100/api/health.

### 5. Run the frontend

In a second terminal:

```
cd frontend
cp .env.example .env
npm install
npm run dev
```

The site runs at http://localhost:5173.

## Deployment

| Part | Where | How |
| --- | --- | --- |
| Frontend | Netlify | Builds the `live` branch. Set `VITE_API_URL` to the API address. |
| Backend | Render (Docker, Frankfurt) | Runs the `live` branch. |
| Database and files | Supabase | Hosted PostgreSQL and a private Storage bucket. |

To release, push `main` to GitHub and then update `live`:

```
git push
git push origin main:live
```

### Render environment variables

Set these on the backend service. Never put them in the repository or in a `VITE_` variable, which is public.

| Name | Purpose |
| --- | --- |
| `ConnectionStrings__DefaultConnection` | Database connection |
| `Jwt__Key` | Token signing key |
| `Seed__Password` | Password for the test accounts |
| `Supabase__Url` | Supabase project address |
| `Supabase__SecretKey` | Server-side Supabase key |
| `Gemini__ApiKey` | Gemini key |
| `Cors__AllowedOrigins__0` | The Netlify site address |

## Security

- No secrets are stored in the repository or sent to the browser.
- Passwords are hashed by ASP.NET Core Identity. Tokens expire after 8 hours.
- Uploaded files are stored in a private bucket and are only served through the API, after a permission check.
- File types are checked by their contents, not their names.
- Every approval action is checked on the server, and a stale page cannot overwrite a newer decision.
- Text found inside documents is treated as data. The AI prompts tell the model to ignore instructions written inside it.

## Testing the main flow

1. Log in as `viewer@dms.test` and upload an invoice on the **Documents** page. When "Extraction complete" appears, click **Submit for approval**.
2. Log in as `reviewer@dms.test` and approve it from **Approvals**.
3. Log in as `manager@dms.test` and approve it.
4. Log in as `finance@dms.test` and approve it. The uploader is notified.
5. Upload the same file again. It is refused as an exact duplicate.
6. Reject a document without a reason. It is refused. Reject one with a reason, then log in as the uploader, correct it and resubmit.
7. As `admin@dms.test`, open a pending document and use **Approve now** or **Reject now**.
8. As `finance@dms.test`, open **Reports**, filter, and export to PDF and Excel. Then open **AI Insights**.
9. Log in as `viewer@dms.test`. Reports and AI Insights are not available.

## Written answers

**Which AI model did I use, and why?**
Google Gemini. The primary model is `gemini-3.5-flash-lite` because it reads invoice PDFs and photos well, is fast, and has a generous free-tier allowance. A larger model hit usage limits during testing. If it fails, `gemini-3.1-flash-lite` is tried automatically. Both are used through the same code, so the models can be swapped in settings.

**What does it cost per document?**
Average input and output tokens per document, multiplied by the current Gemini price per million tokens. The token counts are stored in the ExtractionResults table. On the free tier the cost is zero.

**What was the hardest problem?**
Keeping the approval rules correct when two people act at once, separation of duties across resubmissions, or making AI extraction dependable with different file layouts and rate limits.

**What would I improve with another week?**
Automated tests for the approval rules, email notifications, a paid hosting plan that does not sleep, bulk upload, and stricter validation of extracted amounts against the document.

## Known limits

- The free Render plan sleeps when idle, so the first request can be slow.
- The AI can misread poor scans. Users can correct any field.
- Gemini free-tier limits can be reached when many documents are uploaded quickly. The backup model helps, and the app shows a clear message when a limit is reached.
