import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { type ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { JoinTournamentComponent } from './join-tournament.component';

describe('JoinTournamentComponent', () => {
  let component: JoinTournamentComponent;
  let fixture: ComponentFixture<JoinTournamentComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [JoinTournamentComponent],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    }).compileComponents();
  });

  beforeEach(() => {
    fixture = TestBed.createComponent(JoinTournamentComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it("offers published tournaments in the user's region and picks their own team", () => {
    const http = TestBed.inject(HttpTestingController);
    const flush = (path: RegExp, body: object) => {
      for (const req of http.match((r) => path.test(r.url))) req.flush(body);
    };
    flush(/\/Users\/withToken$/, {
      nickname: 'ana',
      teamTag: 'AAA',
      linkedAccount: { region: 'euw1' },
    });
    flush(/\/Teams\/?$/, [
      { name: 'Other', tag: 'BBB' },
      { name: 'Mine', tag: 'AAA' },
    ]);
    flush(/\/Tournaments\/?$/, [
      { tournamentId: 1, name: 'Joinable', state: 'PUBLISHED', region: 'euw1' },
      { tournamentId: 2, name: 'Wrong region', state: 'PUBLISHED', region: 'kr' },
      { tournamentId: 3, name: 'Started', state: 'ONLINE', region: 'euw1' },
    ]);

    expect(component.tourneysList).toEqual(['Joinable']);
    expect(component.idList).toEqual([1]);
    expect(component.team()?.name).toBe('Mine');

    component.form().setValue({ tourneys: 'Joinable' });
    expect(component.form().valid).toBeTrue();
  });
});
