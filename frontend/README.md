# Frontend

Angular 22 single-page app (standalone components, signals, zoneless, Vitest). It talks only to the API gateway (`http://localhost:5000/api`, set in `src/environments/environment.ts`).

## What is there

- **Login** (`/login`): email and password, sent to `POST /api/auth/login`. The returned JWT and user data are kept in `localStorage` (`realestate.session`).
- **Home** (`/home`): base page for signed-in users. It loads the profile from `GET /api/users/{id}` with the bearer token and has a sign-out button.
- **Auth** (`src/app/core/auth/`):
  - `AuthService`: login, logout, session signal, `isLoggedIn` (checks `expiresAt`);
  - `authInterceptor`: adds `Authorization: Bearer <token>` to gateway calls; a 401 (except on login) signs the user out and opens `/login`;
  - `authGuard` / `guestGuard`: keep guests out of `/home` and signed-in users out of `/login`.

```
src/app/
  core/auth/       session, interceptor, guards, API models
  core/users/      user profile calls
  features/login/  login page
  features/home/   home page
```

## Requirements

Node 24 (the Dev Container installs it). Start the backend first: `re-postgres`, `re-gateway` (see `gateway/README.md`) and the Identity service on port 5001.

## Commands

```bash
npm install
npm start          # dev server on http://localhost:4200
npm test           # unit tests (Vitest), add -- --watch=false for one run
npm run build      # production build into dist/
```

The gateway allows CORS only from `http://localhost:4200`, so use that port.
