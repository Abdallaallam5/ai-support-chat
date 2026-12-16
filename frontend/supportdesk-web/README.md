# Acme Support — Web (Angular)

Angular 22 frontend for the Acme AI Customer Support Chat API.

## Run
```bash
npm install
npm start            # http://localhost:4200
```
The API must be running at `http://localhost:5015` (change it in `src/environments/environment.ts`).

## Structure
```
src/app
├── core/                 # app-wide, no UI
│   ├── models.ts         # types matching the API DTOs
│   ├── services/         # AuthService, ConversationApi/AdminApi, RealtimeService (SignalR), ToastService
│   ├── interceptors/     # adds the JWT, turns API errors into messages
│   └── guards/           # role guard (Customer / Admin), guest guard, home redirect
├── shared/               # reusable UI: message thread, composer, status badge, logo, toasts, pipes
├── layout/shell/         # top bar (logo, live status, user, sign out)
└── features/
    ├── auth/             # login, register
    ├── customer/         # customer chat: my conversations + live chat
    └── admin/            # dashboard: counters, filters, search, take over / reply / return to AI / close
```

## Pages
| URL | Who | What |
|---|---|---|
| `/login`, `/register` | guests | sign in / create a customer account |
| `/chat`, `/chat/new`, `/chat/:id` | Customer | conversations list + live chat with the AI / support agent |
| `/admin`, `/admin/:id` | Admin | status counters, filter, search, conversation actions |

Real-time updates (new messages, status changes, "AI is typing") come from the SignalR hub `/hubs/chat`.
