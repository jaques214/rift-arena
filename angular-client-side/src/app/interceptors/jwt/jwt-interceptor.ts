import { isPlatformBrowser } from '@angular/common';
import type { HttpEvent, HttpHandlerFn, HttpRequest } from '@angular/common/http';
import { inject, PLATFORM_ID } from '@angular/core';
import { environment } from '@environments/environment';
import type { Observable } from 'rxjs';

// Only our own servers get the token, never third parties such as Riot's Data Dragon CDN.
const tokenOrigins = [environment.apiUrl, environment.chatUrl];

export function jwtInterceptor(
  req: HttpRequest<unknown>,
  next: HttpHandlerFn,
): Observable<HttpEvent<unknown>> {
  const currentUser = isPlatformBrowser(inject(PLATFORM_ID))
    ? localStorage.getItem('currentUser')
    : null;
  if (currentUser && tokenOrigins.some((origin) => req.url.startsWith(origin))) {
    req = req.clone({
      setHeaders: {
        Authorization: `Bearer ${currentUser}`,
      },
    });
  }
  return next(req);
}
