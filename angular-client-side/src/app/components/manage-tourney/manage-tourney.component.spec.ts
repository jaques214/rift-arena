import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { type ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, provideRouter } from '@angular/router';
import type { Match } from '@models/match';
import type { State } from '@models/tournament';
import { AuthService } from '@services/auth/auth.service';
import { environment } from '@src/environments/environment';

import { ManageTourneyComponent } from './manage-tourney.component';

const url = `${environment.apiUrl}/api/Tournaments/7`;
const match = (matchId: number, winner: 'A' | null, isPlayoff = false): Match => ({
  matchId,
  round: matchId,
  isPlayoff,
  teamA: { teamId: 1, name: 'Alpha', tag: 'AAA' },
  teamB: { teamId: 2, name: 'Beta', tag: 'BBB' },
  winner,
});

describe('ManageTourneyComponent', () => {
  let fixture: ComponentFixture<ManageTourneyComponent>;
  let http: HttpTestingController;
  let element: HTMLElement;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [ManageTourneyComponent],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        { provide: ActivatedRoute, useValue: { snapshot: { params: { id: '7' } } } },
      ],
    });
    spyOn(TestBed.inject(AuthService), 'getCurrentUserNickname').and.returnValue('Ana');
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(ManageTourneyComponent);
    element = fixture.nativeElement;
    fixture.detectChanges();
  });

  function respond(state: State, matches: Match[] = [], tied = false, creatorNickname = 'Ana') {
    http.expectOne(url).flush({
      tournamentId: 7,
      name: 'Cup',
      state,
      format: 'ROUND_ROBIN',
      creatorNickname,
      maxTeams: 4,
      stages: [],
      finalWinner: 'AAA',
    });
    http.expectOne(`${url}/matches`).flush(matches);
    http.expectOne(`${url}/standings`).flush(
      ['AAA', 'BBB'].map((tag, i) => ({
        position: tied ? 1 : i + 1,
        tag,
        played: 0,
        won: 0,
        lost: 0,
        points: 0,
      })),
    );
    fixture.detectChanges();
  }

  const button = (text: string) =>
    Array.from(element.querySelectorAll('main button')).find((b) =>
      b.textContent?.includes(text),
    ) as HTMLButtonElement;

  it('should publish and then start the tournament', () => {
    respond('NOT_PUBLISHED');
    button('Publish').click();
    http.expectOne({ url: `${url}/publish`, method: 'PUT' }).flush(null);
    respond('PUBLISHED');
    button('Start').click();
    http
      .expectOne({ url: `${environment.apiUrl}/api/Tournaments/startTournament/7`, method: 'POST' })
      .flush(null);
    respond('ONLINE', [match(1, null)]);

    expect(button('Finish').disabled).toBeTrue();
  });

  it('should save a picked winner', () => {
    respond('ONLINE', [match(1, null)]);
    button('BBB').click();

    const request = http.expectOne({ url: `${url}/matches/1/result`, method: 'PUT' });
    expect(request.request.body).toEqual({ winner: 'B' });
    request.flush(null);
    respond('ONLINE', [match(1, 'A')]);
    expect(button('Finish').disabled).toBeFalse();
  });

  it('should offer a playoff when first place is tied', () => {
    respond('ONLINE', [match(1, 'A')], true);
    button('Add playoff round').click();
    http.expectOne({ url: `${url}/finish`, method: 'POST' }).flush({});
    respond('ONLINE', [match(1, 'A'), match(2, null, true)], true);

    expect(element.querySelector('[role=status]')?.textContent).toContain(
      'playoff round was added',
    );
  });

  it('should ask before a correction that deletes playoff rounds', () => {
    const confirmSpy = spyOn(window, 'confirm').and.returnValue(false);
    respond('ONLINE', [match(1, 'A'), match(2, null, true)], true);
    button('BBB').click();

    expect(confirmSpy).toHaveBeenCalled();
    http.expectNone(`${url}/matches/1/result`);
  });

  it("should show the server's error and reload", () => {
    respond('PUBLISHED');
    button('Start').click();
    http
      .expectOne(`${environment.apiUrl}/api/Tournaments/startTournament/7`)
      .flush({ message: 'Needs 3 teams' }, { status: 400, statusText: 'Bad Request' });
    respond('PUBLISHED');

    expect(element.querySelector('[role=alert]')?.textContent).toContain('Needs 3 teams');
    expect(button('Start').disabled).toBeFalse();
  });

  it('should not let anyone but the creator change anything', () => {
    respond('ONLINE', [match(1, null)], false, 'Rui');

    expect(element.querySelector('main button')).toBeNull();
    expect(element.textContent).toContain("Only the tournament's creator");
  });
});
