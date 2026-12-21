import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { catchError, map, of } from 'rxjs';

const DDRAGON = 'https://ddragon.leagueoflegends.com';
// Used if versions.json can't be fetched; profile icons from older patches stay valid.
const FALLBACK_VERSION = '15.24.1';

/** Riot's Data Dragon CDN: static League assets such as profile icons. No API key needed. */
@Injectable({
  providedIn: 'root',
})
export class DataDragonService {
  private http = inject(HttpClient);

  /** Latest patch, e.g. "15.24.1". Fetched once per app load; the first entry is the newest. */
  readonly version = toSignal(
    this.http.get<string[]>(`${DDRAGON}/api/versions.json`).pipe(
      map((versions) => versions[0] ?? FALLBACK_VERSION),
      catchError(() => of(FALLBACK_VERSION)),
    ),
    { initialValue: null },
  );

  profileIconUrl(iconId: number | null | undefined): string | null {
    const version = this.version();
    return version != null && iconId != null
      ? `${DDRAGON}/cdn/${version}/img/profileicon/${iconId}.png`
      : null;
  }
}
