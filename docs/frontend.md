# How to add a page to the frontend

The frontend (`frontend/`) is one Angular 22 app for the whole team. Each service owner adds the pages for their part (Property, Brokerage, Sales, Review) next to the existing ones. This guide shows the steps with a property list as the example; the names are only an example.

## Where things are

```
frontend/src/
  styles.scss                   colours, sizes and the classes that pages share
  environments/environment.ts   apiUrl = http://localhost:5000 (the gateway)
  app/
    app.routes.ts                all routes; signed-in pages are children of the shell
    core/                        shared by every page, owned by the frontend base
      auth/                      session, token interceptor, authGuard / guestGuard / roleGuard, API models
      http/                      describeHttpError, validationMessages
      layout/                    shell: top bar + the routed page below it
      users/                     user profile calls (Identity)
    features/                    one folder per page or group of pages
      login/ register/ home/ profile/ not-found/ properties/ brokerage/ auctions/ sales/
```

- **No Core/App/Infrastructure layers here** (that rule is for the .NET services). The Angular way is `core/` for shared code and `features/` for pages.
- A feature folder holds everything its pages need: components, the service that calls the API, the models (TypeScript types for the JSON) and the tests. Move code to `core/` only when a second feature needs it.
- Style: standalone components, signals, lazy routes (`loadComponent`), all text and code in English.

## 1. The service (calls to the API)

`features/properties/property.models.ts` describes the JSON the service returns (same names as the C# DTO, in camelCase):

```ts
/** One property as `GET /properties` returns it. */
export interface Property {
  id: string;
  title: string;
}
```

`property.service.ts` makes the calls:

```ts
import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { Property } from './property.models';

/** Properties from the Property service (through the gateway). */
@Injectable({ providedIn: 'root' })
export class PropertyService {
  private readonly http = inject(HttpClient);

  /** `GET /properties`. */
  getAll(): Observable<Property[]> {
    return this.http.get<Property[]>(`${environment.apiUrl}/properties`);
  }
}
```

- **Always call through `environment.apiUrl`.** The browser talks only to the gateway (port 5000); the gateway forwards `/properties/**` to the Property service. The paths per service are in [new-service.md](new-service.md); a new path needs a route in `gateway/API/appsettings.json` first.
- **Do not add the token yourself.** `authInterceptor` (`core/auth/`) adds `Authorization: Bearer <token>` to every call that starts with `apiUrl`. On a `401` it signs the user out and opens `/login`.

## 2. The page

`features/properties/properties.page.ts` (with `.html` and `.scss` next to it):

```ts
import { Component, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { catchError, of } from 'rxjs';
import { describeHttpError } from '../../core/http/http-errors';
import { PropertyService } from './property.service';

/** List of all properties. */
@Component({
  selector: 'app-properties-page',
  templateUrl: './properties.page.html',
  styleUrl: './properties.page.scss',
})
export class PropertiesPage {
  /** Why the list could not be loaded; empty when it loaded. */
  protected readonly error = signal('');

  /** undefined while loading, null on error. */
  protected readonly properties = toSignal(
    inject(PropertyService).getAll().pipe(
      catchError((error: unknown) => {
        this.error.set(describeHttpError(error));
        return of(null);
      }),
    ),
    { initialValue: undefined },
  );
}
```

```html
<h1>Properties</h1>
@if (properties(); as list) {
  @for (property of list; track property.id) {
    <p>{{ property.title }}</p>
  } @empty {
    <p>No properties yet.</p>
  }
} @else if (properties() === null) {
  <p class="error" role="alert">Could not load the properties. {{ error() }}</p>
} @else {
  <p>Loading…</p>
}
```

### The look

`src/styles.scss` has the look of the whole app. Use it before you add a style to a page.

| Need | Use |
|---|---|
| Space around the page | `<main class="page">` |
| Title with a button next to it | `<header class="heading">` |
| List of things to act on | `<ul class="rows">` with `<li class="row">`, and `with-photo` for a photo on the left |
| Price or amount | `class="price"` or `class="amount"` |
| Status | `<span class="status" [attr.data-status]="status">` |
| Main button | `<button>`, or `class="button"` on a link |
| Other buttons | `class="secondary"` or `class="danger"` |
| Colour | `var(--brand)`, `var(--primary)` or `var(--muted)`, not your own colour |

## 3. Error messages

Use the helpers from `core/http/http-errors.ts` so every page speaks the same way:

| Status | `describeHttpError` says |
|---|---|
| 0 | Cannot reach the server. Is the gateway running? |
| 400 | Please check the entered data. |
| 401 | Your session has ended. Please sign in again. (the interceptor already opened `/login`) |
| 403 | You are not allowed to do this. |
| 404 | This item does not exist. |
| 429 | Too many attempts. Try again in N s. |
| 502, 503 | The service is not available right now. Try again in a moment. |
| 504 | The server took too long to answer. Try again. |
| other | Something went wrong. Please try again. |

Handle your own cases first and fall back to the helper, like `describeRegisterError` in `features/register/`:

- `400` with field errors (ASP.NET `ValidationProblemDetails`): `validationMessages(error)` returns them as a list.
- `409` or another business error with a ProblemDetails `title`: show `error.error.title`.

## 4. The route and the menu

In `app.routes.ts`, add the page as a **child of the shell route** (the one with `canActivate: [authGuard]`), so only signed-in users reach it and it gets the top bar:

```ts
{
  path: 'properties',
  loadComponent: () =>
    import('./features/properties/properties.page').then((m) => m.PropertiesPage),
},
```

A page that guests may see too (for example a public list) goes outside the shell, next to `login`, without a guard. Put it **before** the `**` route; everything after `**` is never reached.

For a menu entry, add `{ path: '/properties', label: 'Properties' }` to `NAV_LINKS` in `core/layout/nav-links.ts`.

### Pages for some roles only

A page that only some roles may open gets `roleGuard` on its route and the same roles on its menu entry. Example: sellers and brokers manage their properties, buyers do not see the page:

```ts
// app.routes.ts, under the shell (import { roleGuard } from './core/auth/auth.guards')
{
  path: 'my-properties',
  canActivate: [roleGuard('Seller', 'Broker')],
  loadComponent: () =>
    import('./features/my-properties/my-properties.page').then((m) => m.MyPropertiesPage),
},
```

```ts
// core/layout/nav-links.ts
{ path: '/my-properties', label: 'My properties', roles: ['Seller', 'Broker'] },
```

- `authGuard` sends guests to `/login` with the address in `returnUrl`. After the login, the page they wanted opens.
- `roleGuard` sends guests to `/login` and users with another role to `/home`.
- A link without `roles` is shown to everyone; with `roles` only to those roles (`linksForRole`).
- The signed-in user's role is in `inject(AuthService).session()?.role` (`Buyer`, `Seller`, `Broker`). Use it to hide buttons inside a page.
- All of this only hides things in the browser. The real check is always in the service behind the gateway (`[Authorize(Roles = "Seller,Broker")]`), because anyone can call the API directly.

## 5. Tests

Next to the page, `properties.page.spec.ts`. `HttpTestingController` answers the calls, so no backend is needed:

```ts
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { PropertiesPage } from './properties.page';

describe('PropertiesPage', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
  });

  afterEach(() => TestBed.inject(HttpTestingController).verify());

  it('explains that the service is down', async () => {
    const fixture = TestBed.createComponent(PropertiesPage);
    fixture.detectChanges();
    TestBed.inject(HttpTestingController)
      .expectOne((request) => request.url.endsWith('/properties'))
      .flush(null, { status: 503, statusText: 'Service Unavailable' });
    await fixture.whenStable();
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelector('.error')?.textContent).toContain('not available');
  });
});
```

Test at least: the data is shown, and one error. More examples: `features/home/home.page.spec.ts` (HTTP), `features/not-found/not-found.page.spec.ts` (routes).

## 6. Run and check

From `frontend/` (Node 24, in the Dev Container):

```bash
npm ci
npm start                         # http://localhost:4200, the gateway must run on 5000
npm test -- --watch=false         # all tests once
npm run build                     # the same build as in CI
```

Without Node on the machine: `docker compose up -d --build frontend` in `docker/` and open http://localhost:4200 (see `frontend/README.md`).

CI (`.github/workflows/build.yml`, job `frontend`) runs `npm ci`, the build and the tests on every pull request; the `docker` job builds the nginx image.

## Checklist

- [ ] Page, service, models and spec in `features/<name>/`
- [ ] Calls go to `${environment.apiUrl}/...`, and the gateway has a route for that path
- [ ] Errors through `describeHttpError` (plus `validationMessages` for forms)
- [ ] Route in `app.routes.ts`: under the shell for signed-in pages, before `**`; `roleGuard(...)` if only some roles may open it
- [ ] Menu entry in `NAV_LINKS` (`core/layout/nav-links.ts`) if needed, with the same `roles`
- [ ] `npm test -- --watch=false` and `npm run build` pass
