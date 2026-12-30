import { RenderMode, type ServerRoute } from '@angular/ssr';

// The session token lives in localStorage, which the server can't read: pages that need
// a logged-in user are rendered in the browser only.
const userRoutes = [
  'profile',
  'create-team',
  'create-tourney',
  'view-my-team',
  'view-team/:id',
  'join-tournament',
  'requests',
  'manage-tourney/:id',
  'view-my-tourneys',
  'update-tourney/:id',
];

export const serverRoutes: ServerRoute[] = [
  ...userRoutes.map((path): ServerRoute => ({ path, renderMode: RenderMode.Client })),
  {
    path: '**',
    renderMode: RenderMode.Server,
  },
];
