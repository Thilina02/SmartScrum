# SmartScrum AI

AI-powered project management platform — an intelligent Kanban board with Gemini 1.5 Flash automation, real-time updates via SignalR, and a .NET 8 + Next.js architecture.

## Architecture

| Layer | Tech | Role |
|-------|------|------|
| Frontend | Next.js (App Router) + Tailwind | Kanban board, AI buttons, sprint dashboard |
| Backend | ASP.NET Core 8 Minimal API | REST API, business logic, SignalR hub |
| Database | PostgreSQL (Supabase) or SQLite | Issues, sprints, activity logs |
| AI | Google Gemini 1.5 Flash | Requirements refinement, auto-labeling, sprint health |

## Features

- **Kanban Board** — Drag-and-drop columns: To Do, In Progress, Done
- **Issue CRUD** — Create, edit, delete tickets with a modal form
- **AI Product Owner** — "AI Refine" turns vague titles into user stories + acceptance criteria
- **Smart Estimator** — Auto-labels and story points on issue creation (background) + manual re-run
- **Sprint Health AI** — Executive risk assessment with recommendations
- **Real-time Activity Feed** — SignalR pushes live updates when issues change

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Node.js 20+](https://nodejs.org/)
- **Google Gemini API key** (required for AI features)
- **Supabase PostgreSQL** connection string (optional — SQLite used by default for local dev)

## Required API Keys & Config

### 1. Google Gemini API Key (Required for AI)

Get a free key at [Google AI Studio](https://aistudio.google.com/apikey).

Set it in the backend:

```bash
# Option A: Environment variable (recommended)
set Gemini__ApiKey=your-gemini-api-key-here

# Option B: appsettings.Development.json
# "Gemini": { "ApiKey": "your-key" }
```

### 2. Supabase PostgreSQL (Optional — production)

If you use Supabase, provide the connection string:

```bash
set ConnectionStrings__PostgreSQL=Host=db.xxxxx.supabase.co;Port=5432;Database=postgres;Username=postgres;Password=YOUR_PASSWORD;SSL Mode=Require;Trust Server Certificate=true
```

Leave empty to use local SQLite (`smartscrum.db`).

## Quick Start

### 1. Backend

```bash
cd backend/SmartScrum.Api

# Set your Gemini key
set Gemini__ApiKey=your-gemini-api-key

# Optional: Supabase PostgreSQL
# set ConnectionStrings__PostgreSQL=your-connection-string

dotnet run
```

API runs at `http://localhost:5000` · Swagger at `/swagger`

### 2. Frontend

```bash
cd frontend
cp .env.local.example .env.local   # or use the included .env.local
npm run dev
```

App runs at `http://localhost:3000`

## API Endpoints

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/issues` | List all issues |
| POST | `/api/issues` | Create issue (triggers AI auto-label) |
| PUT | `/api/issues/{id}` | Update issue |
| DELETE | `/api/issues/{id}` | Delete issue |
| POST | `/api/ai/refine` | AI Product Owner — refine title into user story |
| POST | `/api/ai/estimate/{id}` | AI estimate story points + labels |
| GET | `/api/sprints/active` | Active sprint summary |
| POST | `/api/ai/sprint-health/{id}` | Sprint Health AI assessment |
| GET | `/api/activity` | Recent activity log |
| WS | `/hubs/activity` | SignalR real-time hub |

## Project Structure

```
SmartScrum/
├── backend/
│   ├── SmartScrum.sln
│   └── SmartScrum.Api/
│       ├── Models/          # Issue, Sprint, ActivityLog
│       ├── Services/        # GeminiService, IssueService, SprintService
│       ├── Hubs/            # SignalR ActivityHub
│       └── Program.cs       # Minimal API routes
└── frontend/
    └── src/
        ├── app/             # Next.js pages
        ├── components/      # Kanban, modals, activity feed
        ├── lib/             # API client, SignalR, utils
        └── types/           # TypeScript interfaces
```

## Resume Talking Points

- **System Integration**: Distributed Next.js frontend ↔ ASP.NET Core headless API with SignalR WebSockets
- **Data Architecture**: EF Core with PostgreSQL (Supabase) or SQLite, relational issue/sprint model
- **Practical AI**: Gemini embedded in workflows — not a chatbot — for ticket scaffolding, JSON classification, and sprint metrics
