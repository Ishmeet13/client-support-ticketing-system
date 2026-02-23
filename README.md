# 🎫 Client Support Ticketing System

A full-featured **C#/.NET 8** support ticketing system with role-based access control, status workflows, analytics dashboards, and SQL Server stored procedures.

---

## 📋 Project Overview

| Feature | Details |
|---|---|
| **Framework** | ASP.NET Core 8 MVC |
| **Language** | C# 12 |
| **Database** | SQL Server (EF Core + Stored Procedures) |
| **Auth** | ASP.NET Identity (role-based) |
| **Frontend** | Bootstrap 5, Chart.js, Bootstrap Icons |
| **Seeded Data** | 520+ simulated tickets, 7 demo users |

---

## 🏗️ Architecture

```
SupportTicketSystem/
├── Controllers/
│   ├── AccountController.cs      # Login, Register, Logout
│   ├── HomeController.cs         # Dashboard with analytics
│   ├── TicketsController.cs      # Full CRUD + status workflow
│   └── AdminController.cs        # User management + analytics
├── Models/
│   ├── ApplicationUser.cs        # Identity user + profile
│   ├── Ticket.cs                 # Core entity + enums
│   ├── TicketComment.cs          # Comment thread
│   ├── TicketHistory.cs          # Audit trail
│   └── ViewModels/
│       └── ViewModels.cs         # All view models
├── Data/
│   ├── AppDbContext.cs            # EF Core configuration
│   └── DbSeeder.cs               # Roles, users, 520+ tickets
├── Views/                        # Razor views (Bootstrap 5)
├── StoredProcedures/
│   └── StoredProcedures.sql      # 8 SQL Server stored procs
└── wwwroot/css/site.css          # Custom styles
```

---

## 👥 Role-Based Access Control

| Role | Permissions |
|---|---|
| **Admin** | Full access: manage users, assign tickets, view all tickets, analytics, change status/priority |
| **Support Agent** | View assigned + unassigned tickets, update status, add comments (including internal notes) |
| **Client** | Create tickets, view own tickets only, add comments, track status |

### Demo Credentials

| Role | Email | Password |
|---|---|---|
| Admin | admin@tickets.com | Admin@123 |
| Agent | agent1@tickets.com | Agent@123 |
| Agent | agent2@tickets.com | Agent@123 |
| Client | client1@tickets.com | Client@123 |
| Client | client2@tickets.com | Client@123 |

---

## 🔄 Status Workflow

```
  ┌─────────┐
  │  Open   │──────────────────────┐
  └────┬────┘                      │
       │ (assign/start)            │ (close without action)
       ▼                           ▼
  ┌────────────┐             ┌──────────┐
  │In Progress │◄────────────│  Closed  │
  └─────┬──┬───┘ (re-open)  └──────────┘
        │  │                       ▲
        │  └──────────┐            │
        ▼             ▼            │
  ┌───────────────┐ ┌──────────┐   │
  │Awaiting Client│ │ Resolved │───┘
  └───────┬───────┘ └──────────┘
          │              ▲
          └──────────────┘
           (client responds / resolved)
```

---

## 📊 Features

### Dashboard
- **Stat cards**: Total, Open, In Progress, Resolved, Closed, Critical, Unassigned
- **Charts**: Category distribution (doughnut), Priority breakdown (bar), 7-day trend (line)
- **Agent performance**: Table with assigned count, resolved count, resolution rate, avg hours
- **Recent tickets**: Quick-access table with status/priority badges

### Ticket Management
- **Create**: Title, description, category (6 types), priority (4 levels)
- **List**: Filterable by status, priority, category; searchable; sortable; paginated
- **Details**: Full info, comment thread (with internal notes for staff), activity timeline
- **Assignment**: Admin assigns agents; auto-transitions to "In Progress"
- **Status transitions**: Enforced workflow with validation

### Admin Panel
- **User Management**: View all users, edit roles, activate/deactivate accounts
- **Analytics**: 30-day volume trend, status/category/priority charts, agent performance

### SQL Server Stored Procedures (8 total)
1. `sp_GetTicketsByStatus` — Status distribution
2. `sp_GetTicketsByPriority` — Priority breakdown with active counts
3. `sp_GetAgentPerformance` — Agent metrics (assigned, resolved, rate, avg hours)
4. `sp_GetTicketHistory` — Full audit trail for a ticket
5. `sp_GetDashboardStats` — Aggregate dashboard numbers
6. `sp_GetTicketTrend` — Daily ticket counts over N days
7. `sp_SearchTickets` — Parameterized search with filtering + pagination
8. `sp_UpdateTicketStatus` — Atomic status change with history logging

---

## 🚀 Setup & Run

### Prerequisites
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [SQL Server](https://www.microsoft.com/sql-server) (LocalDB, Express, or full)

### Steps

```bash
# 1. Clone and navigate
cd SupportTicketSystem

# 2. Update connection string in appsettings.json if needed
#    Default: (localdb)\mssqllocaldb

# 3. Run the application (EF auto-creates DB + seeds data)
dotnet run

# 4. Open browser to https://localhost:5001

# 5. (Optional) Run stored procedures against database
sqlcmd -S "(localdb)\mssqllocaldb" -d SupportTicketDB -i StoredProcedures/StoredProcedures.sql
```

The application automatically:
- Creates the database schema via EF Core
- Seeds 3 roles (Admin, SupportAgent, Client)
- Creates 7 demo users
- Generates 520+ simulated tickets with comments and history

---

## 🛠️ Technologies

| Technology | Usage |
|---|---|
| C# 12 / .NET 8 | Backend logic, MVC pattern |
| ASP.NET Core Identity | Authentication & role-based authorization |
| Entity Framework Core 8 | ORM, migrations, database creation |
| SQL Server | Data persistence, stored procedures |
| Bootstrap 5 | Responsive UI layout |
| Chart.js 4 | Interactive dashboard charts |
| Bootstrap Icons | UI iconography |

---

## 📁 Key Design Decisions

- **Immutable audit log**: Every status change, assignment, and comment is recorded in `TicketHistories`
- **Enforced workflow**: `IsValidTransition()` prevents invalid status jumps
- **Internal notes**: Staff can post comments invisible to clients
- **Auto-numbering**: Tickets get sequential `TKT-XXXXX` identifiers
- **Soft delete users**: `IsActive` flag instead of hard delete
- **Deterministic seed**: `Random(42)` ensures consistent demo data across runs
