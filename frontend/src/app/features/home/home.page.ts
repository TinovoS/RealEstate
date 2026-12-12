import { Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { catchError, of } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { UserService } from '../../core/users/user.service';

/** Base page for signed-in users: shows who is signed in and lets them sign out. */
@Component({
  selector: 'app-home-page',
  imports: [RouterLink],
  templateUrl: './home.page.html',
  styleUrl: './home.page.scss',
})
export class HomePage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly session = this.auth.session;

  /** Profile loaded from `GET /api/users/{id}` with the bearer token; null on error. */
  protected readonly profile = toSignal(
    inject(UserService)
      .getProfile(this.auth.session()?.userId ?? '')
      .pipe(catchError(() => of(null))),
    { initialValue: undefined },
  );

  protected logout(): void {
    this.auth.logout();
    void this.router.navigate(['/login']);
  }
}
