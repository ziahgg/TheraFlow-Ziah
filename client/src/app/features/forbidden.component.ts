import { Component } from '@angular/core';

@Component({
  selector: 'app-forbidden',
  standalone: true,
  template: `
    <div class="forbidden">
      <h1>Not available for your role</h1>
      <p>This area isn't part of what your account can see. Try the navigation above.</p>
    </div>
  `,
  styles: `
    .forbidden {
      max-width: 480px;
      margin: var(--space-10) auto;
      text-align: center;
      color: var(--color-text-muted);
    }
  `,
})
export class ForbiddenComponent {}
