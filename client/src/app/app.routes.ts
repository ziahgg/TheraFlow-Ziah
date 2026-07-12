import { Routes } from '@angular/router';
import { authGuard } from './core/auth/auth.guard';
import { roleGuard } from './core/auth/role.guard';
import { ROLES } from './core/models/user.model';

export const routes: Routes = [
  { path: 'login', loadComponent: () => import('./features/login/login.component').then((m) => m.LoginComponent) },
  {
    path: 'forbidden',
    loadComponent: () => import('./features/forbidden.component').then((m) => m.ForbiddenComponent),
  },
  {
    path: 'app',
    canActivate: [authGuard],
    loadComponent: () => import('./shared/ui/shell/shell.component').then((m) => m.ShellComponent),
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'calendar' },
      {
        path: 'calendar',
        canActivate: [roleGuard([ROLES.Therapist, ROLES.Admin])],
        loadComponent: () =>
          import('./features/scheduling/calendar/calendar.component').then((m) => m.CalendarComponent),
      },
      {
        path: 'notes',
        canActivate: [roleGuard([ROLES.Therapist, ROLES.Admin])],
        loadComponent: () => import('./features/notes/list/notes-list.component').then((m) => m.NotesListComponent),
      },
      {
        path: 'notes/:id',
        canActivate: [roleGuard([ROLES.Therapist, ROLES.Admin])],
        loadComponent: () =>
          import('./features/notes/editor/note-editor.component').then((m) => m.NoteEditorComponent),
      },
      {
        path: 'billing',
        canActivate: [roleGuard([ROLES.BillingStaff, ROLES.Admin])],
        loadComponent: () =>
          import('./features/billing/invoice-list/invoice-list.component').then((m) => m.InvoiceListComponent),
      },
    ],
  },
  { path: '', pathMatch: 'full', redirectTo: 'login' },
  { path: '**', redirectTo: 'login' },
];
