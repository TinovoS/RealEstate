import { Component, inject } from '@angular/core';
import { Router, RouterLink } from '@angular/router';

/** Shown for any address the app does not know (route `**`), for guests and signed-in users. */
@Component({
  selector: 'app-not-found-page',
  imports: [RouterLink],
  templateUrl: './not-found.page.html',
  styleUrl: './not-found.page.scss',
})
export class NotFoundPage {
  /** The address the user tried to open. */
  protected readonly path = inject(Router).url;
}
