import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';

/** Root component: only hosts the routed page. */
@Component({
  imports: [RouterOutlet],
  selector: 'app-root',
  templateUrl: './app.html',
  styleUrl: './app.scss',
})
export class App {}
