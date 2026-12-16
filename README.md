# AI Customer Support Chat

An AI-powered customer support chat built with **ASP.NET Core 10** and **Angular**.
The AI answers customers first from a company knowledge base. A human agent can take over at any moment from the admin dashboard.

> This is a demo version. "Acme" and "Acme ERP" are a fictional company and product used for the sample knowledge base.

## Features
- Real-time chat between customers, the AI assistant and human agents (SignalR)
- AI answers from the company's own knowledge base (Markdown files injected into the prompt)
- Two AI providers behind one interface: any OpenAI-compatible API (Gemini, Groq, OpenAI) or a local Ollama model
- "Talk to a human" button: the chat moves to the support team
- Admin dashboard: take over, reply, return the chat to the AI, or close it
- Automatic escalation when the AI cannot solve the problem
- JWT authentication with Customer and Admin roles
- Race-safe hand-off between AI and humans (background worker + SQL Server `rowversion`)

## Tech stack
| Layer | Technologies |
|---|---|
| Backend | ASP.NET Core 10 Web API, C#, Clean Architecture |
| Data | SQL Server, Entity Framework Core 10 |
| Real-time | SignalR |
| AI | OpenAI-compatible API (Gemini), Ollama (local fallback) |
| Auth | JWT, role-based authorization, PBKDF2 password hashing |
| Frontend | Angular 22, TypeScript, SignalR client |

## Architecture
```
SupportDesk.sln
├── Modelfile                      ← Ollama model settings
├── frontend/supportdesk-web       ← Angular app (customer chat + admin dashboard)
└── src
    ├── SupportDesk.Domain         ← Entities, enums, conversation state machine
    ├── SupportDesk.Application    ← Use cases, DTOs, interfaces, prompt builder, strategies
    ├── SupportDesk.Infrastructure ← EF Core, repositories, AI clients, JWT, background worker
    └── SupportDesk.Api            ← Controllers, SignalR hub, exception handling, DI
```
Dependencies point inwards only: `Api → Infrastructure → Application → Domain`.

## Conversation state machine
| Status | Who replies | Transitions |
|---|---|---|
| `AiActive` | AI | → `NeedsReply` (AI escalates or fails), → `HumanActive` (admin take-over), → `Ended` |
| `NeedsReply` | nobody yet (AI is silent) | → `HumanActive`, → `Ended` |
| `HumanActive` | the assigned admin only | → `AiActive` (return to AI), → `Ended` |
| `Ended` | nobody | — |

All transitions live in `Conversation` (Domain), so the rule *"only one party responds at a time"* is enforced in one place.
Every message is stored with its `SenderType`: `Customer`, `Ai`, `Admin`, `System`.

**Race protection.** The AI reply is generated in a background worker. Before saving, the worker re-reads the status. The `Conversation` row also has a SQL Server `rowversion`. So if an admin takes over while the model is still generating, the AI answer is dropped. Two admins taking over at the same moment also can't both win.

## Design patterns (where and why)
| Pattern | Where | Why |
|---|---|---|
| Repository + Unit of Work | `IUserRepository`, `IConversationRepository`, `IMessageRepository`, `IUnitOfWork` | Application layer doesn't know EF Core; easy to test with in-memory fakes |
| Dependency Injection | All layers (`AddApplication`, `AddInfrastructure`) | Loose coupling, testability |
| Factory | `IHttpClientFactory` for Ollama; `MessageFactory` | Pooled HttpClients; one place that creates each message type with the correct sender |
| Strategy | `IReplyStrategy` → `AiReplyStrategy` / `HumanReplyStrategy` + `ReplyStrategyResolver` | Who answers a customer message depends on the conversation status |
| Builder | `ChatPromptBuilder` | Builds the LLM message list (system + customer context + history) step by step |
| Singleton | DI lifetimes: `AiReplyQueue`, `MessageFactory`, `IPasswordHasher`, `IJwtTokenGenerator`, options | One shared instance for stateless/shared services. Lifetime is managed by the container, not a hand-written singleton |

## API
All endpoints return JSON; errors use RFC 7807 `ProblemDetails` (400 / 401 / 403 / 404 / 409). Enums are serialized as strings.

**Auth**
- `POST /api/auth/register` — new customer
- `POST /api/auth/login` → `{ accessToken, expiresAt, user }`
- `GET  /api/auth/me`

**Customer** (`Customer` role)
- `POST /api/conversations` — `{ title?, initialMessage? }`
- `GET  /api/conversations` — my conversations
- `GET  /api/conversations/{id}` — conversation + messages
- `POST /api/conversations/{id}/messages` — `{ content }` → `202 Accepted` (AI reply arrives via SignalR)
- `POST /api/conversations/{id}/end`

**Admin** (`Admin` role)
- `GET  /api/admin/conversations?status=AiActive|NeedsReply|HumanActive|Ended&search=&page=1&pageSize=20`
- `GET  /api/admin/conversations/stats` — counters per status
- `GET  /api/admin/conversations/{id}`
- `POST /api/admin/conversations/{id}/take-over`
- `POST /api/admin/conversations/{id}/messages` — `{ content }`
- `POST /api/admin/conversations/{id}/return-to-ai`
- `POST /api/admin/conversations/{id}/close`

**Health**
- `GET /api/health` and `GET /api/health/ai` (Ollama reachable + model installed)

**SignalR** — connect to `/hubs/chat?access_token=<JWT>`. Server → client events:
- `MessageCreated(MessageDto)`
- `ConversationUpdated(ConversationSummaryDto)`
- `AiTyping({ conversationId, isTyping })`

Customers receive events for their own conversations; admins receive events for all conversations.

## Run locally
1. **Database**: set `ConnectionStrings:DefaultConnection` in `src/SupportDesk.Api/appsettings.json` (SQL Server Express or LocalDB). The database is migrated automatically on startup.
2. **AI provider** (pick one):
   - Online: keep `Ai:Provider = OpenAiCompatible` and set the key with user-secrets:
     ```bash
     dotnet user-secrets set "OpenAiCompatible:ApiKey" "<your-key>" --project src/SupportDesk.Api
     ```
   - Local: set `Ai:Provider = Ollama`, then
     ```bash
     ollama pull qwen3:4b
     ollama create supportdesk -f Modelfile
     ```
3. **Run the API**
   ```bash
   dotnet run --project src/SupportDesk.Api
   ```
   Swagger: `http://localhost:5015/swagger`
4. **Run the frontend**
   ```bash
   cd frontend/supportdesk-web
   npm install
   npm start
   ```
   Open `http://localhost:4200`.

A development admin is seeded from `appsettings.Development.json` (`admin@supportdesk.local` / `ChangeMe!123`). Change it, and keep `Jwt:SecretKey` and API keys in user-secrets or environment variables.

## Customize the assistant
- `src/SupportDesk.Api/Prompts/support-assistant.md`: the assistant's rules and the `[ESCALATE]` convention
- `src/SupportDesk.Api/Knowledge/*.md`: the knowledge base (replace the Acme sample with your own)

## Author
**Abdalla Allam** — Back-End .NET Developer
[LinkedIn](https://www.linkedin.com/in/abdalla-allam-483562272) · [GitHub](https://github.com/Abdallaallam5)
