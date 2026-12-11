import { Component, inject } from '@angular/core';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-dashboard',
  template: `
    <div style="background: #fff; border: 1px solid #e2e8f0; border-radius: 12px; padding: 1.5rem;">
      <h2 style="margin: 0 0 0.5rem; color: #0f172a;">
        Welcome, {{ authService.user()?.fullName }}!
      </h2>
      <p style="margin: 0; color: #475569;">
        Role: <strong>{{ authService.user()?.role }}</strong> &middot;
        Branch: <strong>{{ authService.user()?.branchName }}</strong>
      </p>
      <p style="margin: 1rem 0 0; color: #64748b; font-size: 0.9rem;">
        Part 2 authentication is active (JWT + Redis refresh session). Ready for Part 3: Catalog &amp; Redis Product Cache.
      </p>
    </div>
  `,
})
export class DashboardComponent {
  readonly authService = inject(AuthService);
}
