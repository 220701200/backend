# backend/README.md — Online Doctor Consultation

# Online Doctor Consultation — Backend

A production-ready [**ASP.NET](http://ASP.NET) Core 8** REST API + background worker for an online doctor consultation platform, featuring JWT authentication, real-time chat via SignalR, Redis caching, and RabbitMQ async messaging.

---

## Tech Stack

| Layer | Technology |
| --- | --- |
| API Framework | [ASP.NET](http://ASP.NET) Core 8 (Web API) |
| Database | PostgreSQL 16 + EF Core 8 (Npgsql) |
| Caching | Redis 7 (StackExchange.Redis) |
| Messaging | RabbitMQ 3 (RabbitMQ.Client 6.8.1) |
| Real-time | [ASP.NET](http://ASP.NET) Core SignalR |
| Auth | JWT Bearer + Refresh Tokens (stored in Redis) |
| Architecture | Clean Architecture (Domain / Application / Infrastructure / API / Worker) |

---

## Project Structure

```
backend/
├── backend.sln
├── Domain/                  # Entities, interfaces — pure C#, no dependencies
├── Application/             # DTOs, services, business logic
├── Infrastructure/          # EF Core, Redis, RabbitMQ, repositories
├── ConsultationApi/         # ASP.NET Core Web API (controllers, SignalR hub)
└── ConsultationWorker/      # Background worker (RabbitMQ consumer → notifications)
```

---

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Docker Desktop](https://www.docker.com/products/docker-desktop) (for Postgres, Redis, RabbitMQ)
- [dotnet-ef CLI tool](https://learn.microsoft.com/en-us/ef/core/cli/dotnet)

Install the EF Core CLI tool if not already installed:

```bash
dotnet tool install --global dotnet-ef
```

---

## Quick Start

### 1. Start Infrastructure (Docker)

```bash
# PostgreSQL
docker run -d --name postgres \
  -p 5432:5432 \
  -e POSTGRES_PASSWORD=yourpassword \
  postgres:16

# Redis
docker run -d --name redis \
  -p 6379:6379 \
  redis:7

# RabbitMQ (with management UI)
docker run -d --name rabbitmq \
  -p 5672:5672 -p 15672:15672 \
  rabbitmq:3-management
```

### 2. Configure Connection Strings

Edit `ConsultationApi/appsettings.json` and `ConsultationWorker/appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=consultation_db;Username=postgres;Password=yourpassword"
  },
  "Redis": { "ConnectionString": "localhost:6379" },
  "RabbitMQ": { "Host": "localhost", "Port": "5672", "Username": "guest", "Password": "guest" },
  "Jwt": {
    "Secret": "YourSuperSecretKeyThatIsAtLeast32CharsLong!!",
    "Issuer": "ConsultationApi",
    "Audience": "ConsultationApp"
  }
}
```

### 3. Run Database Migration

From the `backend/` folder:

```bash
dotnet ef migrations add InitialCreate \
  --project Infrastructure \
  --startup-project ConsultationApi
```

> **Note:** Migrations are also auto-applied on API startup via `db.Database.MigrateAsync()`.
> 

### 4. Run the API

```bash
cd backend/ConsultationApi
dotnet run
```

- Swagger UI: [**http://localhost:5000/swagger**](http://localhost:5000/swagger)
- Auto-migrates DB and seeds test data on first run.

### 5. Run the Worker

In a separate terminal:

```bash
cd backend/ConsultationWorker
dotnet run
```

> Start the API **before** the Worker, or ensure RabbitMQ queues are declared first.
> 

---

## API Endpoints

### Auth — `/api/auth`

| Method | Endpoint | Auth | Description |
| --- | --- | --- | --- |
| POST | /api/auth/register | None | Register Patient or Doctor |
| POST | /api/auth/login | None | Login → returns JWT + refresh token |
| POST | /api/auth/refresh | None | Refresh access token |
| GET | /api/auth/me | Bearer | Get current user profile |

### Doctors — `/api/doctors`

| Method | Endpoint | Auth | Description |
| --- | --- | --- | --- |
| GET | /api/doctors | None | List doctors (filter by specialization, date) |
| GET | /api/doctors/{id} | None | Get doctor profile + slots |
| PUT | /api/doctors/profile | Doctor | Update own profile |
| POST | /api/doctors/slots | Doctor | Create availability slot |
| DELETE | /api/doctors/slots/{slotId} | Doctor | Delete unbooked slot |
| PATCH | /api/doctors/availability | Doctor | Toggle availability on/off |
| GET | /api/doctors/{id}/reviews | None | Get doctor reviews (paginated) |

### Appointments — `/api/appointments`

| Method | Endpoint | Auth | Description |
| --- | --- | --- | --- |
| POST | /api/appointments | Patient | Book an appointment |
| GET | /api/appointments | Bearer | List own appointments (filter by status) |
| GET | /api/appointments/{id} | Bearer | Get appointment detail |
| PATCH | /api/appointments/{id}/confirm | Doctor | Confirm appointment |
| PATCH | /api/appointments/{id}/cancel | Bearer | Cancel appointment |
| POST | /api/appointments/{id}/session/start | Doctor | Start consultation session |
| POST | /api/appointments/{id}/session/end | Doctor | End consultation session |
| POST | /api/appointments/{id}/review | Patient | Submit review after completion |

### Sessions (Chat REST) — `/api/sessions`

| Method | Endpoint | Auth | Description |
| --- | --- | --- | --- |
| GET | /api/sessions/{sessionId}/messages | Bearer | Get paginated chat history |
| POST | /api/sessions/{sessionId}/messages | Bearer | Send a chat message (REST) |
| PATCH | /api/sessions/{sessionId}/messages/read | Bearer | Mark messages as read |

### Notifications — `/api/notifications`

| Method | Endpoint | Auth | Description |
| --- | --- | --- | --- |
| GET | /api/notifications | Bearer | Get all notifications |
| PATCH | /api/notifications/{id}/read | Bearer | Mark one as read |
| PATCH | /api/notifications/read-all | Bearer | Mark all as read |

---

## SignalR Hub — `/hubs/consultation`

Connect with JWT via query string: `?access_token=<JWT>`

| Method (Client → Server) | Parameters | Description |
| --- | --- | --- |
| JoinSession | sessionId: string | Join a consultation room |
| LeaveSession | sessionId: string | Leave the room |
| SendMessage | sessionId, text | Send real-time chat message |
| MarkRead | sessionId: string | Mark messages as read |

| Event (Server → Client) | Payload | Description |
| --- | --- | --- |
| UserJoined | { userId, name } | Broadcasted when user joins |
| ReceiveMessage | { senderId, senderName, text, sentAt } | New chat message |

---

## RabbitMQ Events

Exchange: `appointment.exchange` (direct)

| Routing Key | Queue | Triggered By | Worker Action |
| --- | --- | --- | --- |
| appointment.booked | appointment.booked.queue | Patient books slot | Notify doctor of new request |
| appointment.confirmed | appointment.confirmed.queue | Doctor confirms | Notify patient of confirmation |
| appointment.cancelled | appointment.cancelled.queue | Either party cancels | Notify both patient and doctor |
| consultation.completed | consultation.completed.queue | Doctor ends session | Notify patient to leave review |

All queues have a corresponding **Dead Letter Queue** (`.dlq` suffix) for failed messages.

---

## Redis Cache Keys

| Key Pattern | TTL | Content |
| --- | --- | --- |
| doctors:list:{filter} | 5 min | Doctor list results |
| doctors:{id}:profile | 10 min | Individual doctor profile |
| refresh:{token} | 7 days | Refresh token → userId |
| user:token:{userId} | 15 min | Latest access token |
| session:active:{sessionId}:{userId} | 30 min | SignalR connection ID |

---

## Test Credentials (Seeded on First Run)

| Role | Email | Password |
| --- | --- | --- |
| Admin | [admin@consultation.com](mailto:admin@consultation.com) | Admin@123 |
| Doctor (Cardiology) | [sarah.doctor@consultation.com](mailto:sarah.doctor@consultation.com) | Doctor@123 |
| Doctor (Dermatology) | [michael.doctor@consultation.com](mailto:michael.doctor@consultation.com) | Doctor@123 |
| Doctor (Cardiology) | [emily.doctor@consultation.com](mailto:emily.doctor@consultation.com) | Doctor@123 |
| Patient | [john.patient@consultation.com](mailto:john.patient@consultation.com) | Patient@123 |
| Patient | [jane.patient@consultation.com](mailto:jane.patient@consultation.com) | Patient@123 |

---

## Swagger Testing Flow

1. **Register or Login** via `POST /api/auth/login` → copy `accessToken`
2. Click **Authorize** in Swagger UI → enter `Bearer <token>`
3. **Patient flow:** GET doctors → book appointment → confirm (as doctor) → start session → chat → end session → review
4. **Check notifications:** `GET /api/notifications` after each appointment event
5. **RabbitMQ UI:** [http://localhost:15672](http://localhost:15672) (guest/guest) → check queues and messages

---

## Appointment Lifecycle

```mermaid
flowchart LR
    A[Pending] -->|Doctor confirms| B[Confirmed]
    B -->|Doctor starts session| C[InProgress]
    C -->|Doctor ends session| D[Completed]
    A -->|Anyone cancels| E[Cancelled]
    B -->|Anyone cancels| E
```

---

## Common Issues

| Error | Fix |
| --- | --- |
| NU1605 package downgrade on ConsultationApi | Add explicit PackageReference for Microsoft.EntityFrameworkCore 8.0.11 and RabbitMQ.Client 6.8.1 in ConsultationApi.csproj |
| Worker: queue NOT_FOUND on startup | Start ConsultationApi first (it declares the queues), or add queue declaration in NotificationConsumer constructor |
| Migration fails | Ensure Postgres is running and connection string is correct |
| 401 on Swagger | Click Authorize and enter "Bearer " followed by your token (with the space) |