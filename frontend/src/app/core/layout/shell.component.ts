import { Component, computed, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from '../auth/auth.service';
import { NAV_LINKS, linksForRole } from './nav-links';

/**
 * Frame for every page of a signed-in user: the top bar with navigation and sign-out,
 * and below it the routed page. New pages for signed-in users go in as children of this route.
 */
@Component({
  selector: 'app-shell',
  imports: [RouterLink, RouterLinkActive, RouterOutlet],
  templateUrl: './shell.component.html',
  styleUrl: './shell.component.scss',
})
export class ShellComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly session = this.auth.session;

  /** Links shown in the top bar: only those meant for the user's role (see `nav-links.ts`). */
  protected readonly links = computed(() => linksForRole(NAV_LINKS, this.session()?.role));

  protected logout(): void {
    this.auth.logout();
    void this.router.navigate(['/login']);
  }
}
