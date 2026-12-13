import { Component, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { catchError, of } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { UserService } from '../../core/users/user.service';
import { describeHttpError } from '../../core/http/http-errors';

/** Base page for signed-in users: shows who is signed in and their profile. */
@Component({
  selector: 'app-home-page',
  imports: [RouterLink],
  templateUrl: './home.page.html',
  styleUrl: './home.page.scss',
})
export class HomePage {
  private readonly auth = inject(AuthService);

  protected readonly session = this.auth.session;

  /** Why the profile could not be loaded, e.g. the gateway is not running. */
  protected readonly profileError = signal('');

  /** Profile loaded from `GET /api/users/{id}` with the bearer token; null on error. */
  protected readonly profile = toSignal(
    inject(UserService)
      .getProfile(this.auth.session()?.userId ?? '')
      .pipe(
        catchError((error: unknown) => {
          this.profileError.set(describeHttpError(error));
          return of(null);
        }),
      ),
    { initialValue: undefined },
  );
}
