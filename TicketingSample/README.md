# TicketingSample 

A simplified **offline** ticketing system (ASP.NET Core Web API + EF Core + SQLite) for internal support requests.

## Features
- Two roles: **Employee** and **Admin**
- JWT-based authentication
- Employees can create tickets + view their own tickets
- Admins can view all tickets, update status/assignment, delete tickets, and view stats
- Local SQLite database (`ticketing.db`) created automatically on first run

---

## Requirements
- .NET SDK 10.x

---

## How to run
From the project folder:

```bash
dotnet restore
dotnet run
```

Swagger UI will be available (in Development):
- `https://localhost:{PORT}/swagger`

> If you run into HTTPS dev-certificate issues, you can either trust the cert (`dotnet dev-certs https --trust`) or change `app.UseHttpsRedirection()` in `Program.cs`.

---

## Database seeding (initial users + sample tickets)
Seeding runs automatically on startup (`DbInitializer.SeedAsync(...)`) **only if there are no users**.

Seeded users:

| Role | Email | Password |
|---|---|---|
| Admin | `admin@example.com` | `Admin123!` |
| Employee | `employee@example.com` | `Employee123!` |

---

## API Endpoints
### Authentication
- `POST /auth/login` (public)

### Ticket management
- `POST /tickets` (Employee only)
- `GET /tickets/my` (Employee only)
- `GET /tickets` (Admin only)
- `PUT /tickets/{id}` (Admin only)
- `GET /tickets/stats` (Admin only)

### Bonus
- `GET /tickets/{id}` (creator OR assigned admin OR any admin)
- `DELETE /tickets/{id}` (Admin only)

---

## Curl examples
### 1) Login as employee
```bash
curl -k -X POST https://localhost:5001/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"employee@example.com","password":"Employee123!"}'
```

Copy the returned `token`.

### 2) Create a ticket (employee)
```bash
curl -k -X POST https://localhost:5001/tickets \
  -H "Authorization: Bearer YOUR_TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"title":"Printer is jammed","description":"3rd floor printer stuck on paper feed.","priority":"High"}'
```

### 3) List my tickets (employee)
```bash
curl -k https://localhost:5001/tickets/my \
  -H "Authorization: Bearer YOUR_TOKEN"
```

### 4) Login as admin
```bash
curl -k -X POST https://localhost:5001/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"admin@example.com","password":"Admin123!"}'
```

### 5) List all tickets (admin)
```bash
curl -k https://localhost:5001/tickets \
  -H "Authorization: Bearer ADMIN_TOKEN"
```

### 6) Update a ticket status/assignment (admin)
Set `AssignedToUserId` to a real admin GUID. Use `Guid.Empty` (`00000000-0000-0000-0000-000000000000`) to unassign.

```bash
curl -k -X PUT https://localhost:5001/tickets/{TICKET_ID} \
  -H "Authorization: Bearer ADMIN_TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"status":"InProgress","assignedToUserId":"00000000-0000-0000-0000-000000000000"}'
```

### 7) Ticket stats (admin)
```bash
curl -k https://localhost:5001/tickets/stats \
  -H "Authorization: Bearer ADMIN_TOKEN"
```

---

## Assumptions / decisions
- Users/roles are implemented using **ASP.NET Core Identity** (GUID keys).
- Passwords are stored as **hashed** values managed by Identity (no plain-text passwords are stored).
- Ticket enums (`Status`, `Priority`) are stored as **strings** in SQLite for readability.
- Timestamps are stored and returned in **UTC**.
- Database is created with `EnsureCreated()` for a simple offline setup (no migrations required).

> Note: If you ran a previous non-Identity version, delete the old `ticketing.db` so the Identity tables can be created cleanly.

