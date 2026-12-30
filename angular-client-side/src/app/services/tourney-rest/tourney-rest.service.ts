import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import type { Match, MatchSide, Standing } from '@models/match';
import type { Tournament } from '@src/app/models/tournament';
import { environment } from '@src/environments/environment';
import type { Observable } from 'rxjs';

const endpoint = `${environment.apiUrl}/api/Tournaments/`;
const httpOptions = {
  headers: new HttpHeaders({
    'Content-Type': 'application/json',
  }),
};

@Injectable({
  providedIn: 'root',
})
export class TourneyRestService {
  private http = inject(HttpClient);

  getTourneys(): Observable<Tournament[]> {
    return this.http.get<Tournament[]>(endpoint, httpOptions);
  }

  getTourney(id: number): Observable<Tournament> {
    return this.http.get<Tournament>(endpoint + id, httpOptions);
  }

  addTeam(id: number, nickname: string): Observable<Tournament> {
    return this.http.put<Tournament>(
      `${endpoint}${id}/addMyTeam`,
      JSON.stringify({ Nickname: nickname }),
      httpOptions,
    );
  }

  updateTourney(obj: object, id: number): Observable<Tournament> {
    return this.http.put<Tournament>(
      `${endpoint}${id}`,
      // { Name: name, Tag: tag, Poster: poster }
      JSON.stringify(obj),
      httpOptions,
    );
  }

  createTourney(tourney: object): Observable<Tournament> {
    return this.http.post<Tournament>(`${endpoint}createTournament`, tourney, httpOptions);
  }

  getUserTourneys(): Observable<Tournament[]> {
    return this.http.get<Tournament[]>(`${endpoint}getUserTournaments`, httpOptions);
  }

  publishTourney(id: number): Observable<void> {
    return this.http.put<void>(`${endpoint}${id}/publish`, null, httpOptions);
  }

  startTourney(id: number): Observable<void> {
    return this.http.post<void>(`${endpoint}startTournament/${id}`, null, httpOptions);
  }

  /** The matches of a round robin tournament, by round. Empty until it starts. */
  getMatches(id: number): Observable<Match[]> {
    return this.http.get<Match[]>(`${endpoint}${id}/matches`, httpOptions);
  }

  getStandings(id: number): Observable<Standing[]> {
    return this.http.get<Standing[]>(`${endpoint}${id}/standings`, httpOptions);
  }

  setMatchResult(id: number, matchId: number, winner: MatchSide): Observable<void> {
    return this.http.put<void>(
      `${endpoint}${id}/matches/${matchId}/result`,
      { winner },
      httpOptions,
    );
  }

  /** Closes the tournament, or adds a playoff round and leaves it ONLINE if first place is tied. */
  finishTourney(id: number): Observable<Tournament> {
    return this.http.post<Tournament>(`${endpoint}${id}/finish`, null, httpOptions);
  }
}
