# Frontend

Angular 22 single-page app (standalone components, signals, zoneless, Vitest). It talks only to the API gateway (`http://localhost:5000`, set in `src/environments/environment.ts`).

Adding a page for your service: [docs/frontend.md](../docs/frontend.md).

## What is there

- **Login** (`/login`): email and password, sent to `POST /auth/login`. The returned JWT and user data are kept in `localStorage` (`realestate.session`).
- **Register** (`/register`): first name, last name, email, password and role (Buyer, Seller, Broker), sent to `POST /auth/register`; on success the user is signed in at once. Server validation messages (e.g. password rules) are shown as they come.
- **Home** (`/home`): a search by city, type and price, the first step for a seller or a broker, and the newest properties from `GET /properties`.
- **Shell** (`src/app/core/layout/`): frame for every signed-in page, with the top bar (Home, Profile, the user's name, Sign out) and the routed page below it. Add a new signed-in page as a child of the shell route in `app.routes.ts` and, if it needs a menu entry, to `NAV_LINKS` in `core/layout/nav-links.ts` (a link with `roles` is shown only to those roles).
- **Profile** (`/profile`): change the first and last name (`PATCH /users/{id}`; the stored session gets the new name) and the password (`PUT /users/{id}/password` with the current and the new password, typed twice). Server messages such as a wrong current password or the password rules are shown as they come.
- **Auth** (`src/app/core/auth/`):
  - `AuthService`: login, logout, session signal, `isLoggedIn` (checks `expiresAt`);
  - `authInterceptor`: adds `Authorization: Bearer <token>` to gateway calls; a 401 (except on login) signs the user out and opens `/login`;
  - `authGuard` / `guestGuard`: send guests to `/login` and then back to the page they opened, and keep signed-in users out of `/login` and `/register`.
  - `roleGuard('Seller', 'Broker')`: only users with one of these roles open the page; guests go to `/login`, other roles to `/home`. It only hides pages; the services check the role again.

```
src/app/
  core/auth/       session, interceptor, guards, API models
  core/http/       shared error messages (describeHttpError, validationMessages)
  core/users/      user profile calls (read, rename, change password)
  core/layout/     shell with the top bar for signed-in pages
  features/login/     login page
  features/register/  sign-up page
  features/home/      home page
  features/profile/   profile page
  features/properties/  property list, detail page and the seller's pages
  features/brokerage/   offers, contracts and the broker's listings
  features/auctions/    open auctions, and the auction on the property's page
  features/sales/       choosing a buyer, and the sale after the auction
src/styles.scss      colours, sizes and the classes that pages share
public/fonts/        Archivo font and its license (OFL)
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

## Docker

The image builds the app with Node 24 and serves it with nginx (non-root, port 8080). From the `docker/` folder:

```bash
docker compose up -d --build frontend   # also starts the gateway
```

Then open http://localhost:4200. No Node is needed on the machine. Unknown paths such as `/home` return `index.html`, so a page reload keeps working. The gateway URL is built into the bundle; to change it, edit `src/environments/environment.ts` and rebuild.
