import type { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, type OnInit, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { NavBarComponent } from '@components/nav-bar/nav-bar.component';
import {
  type MatchResult,
  RoundScheduleComponent,
} from '@components/round-schedule/round-schedule.component';
import { StandingsTableComponent } from '@components/standings-table/standings-table.component';
import type { Match, Standing } from '@models/match';
import { FORMAT_LABELS, type Tournament } from '@models/tournament';
import { AuthService } from '@services/auth/auth.service';
import { TourneyRestService } from '@services/tourney-rest/tourney-rest.service';
import { forkJoin, type Observable, of, switchMap } from 'rxjs';

type TourneyData = { tourney: Tournament; matches: Match[]; standings: Standing[] };

@Component({
  selector: 'app-manage-tourney',
  templateUrl: './manage-tourney.component.html',
  styleUrls: ['./manage-tourney.component.css'],
  imports: [NavBarComponent, RouterLink, RoundScheduleComponent, StandingsTableComponent],
})
export class ManageTourneyComponent implements OnInit {
  private tourneyRest = inject(TourneyRestService);
  private auth = inject(AuthService);
  private id = Number(inject(ActivatedRoute).snapshot.params['id']);

  readonly formatLabels = FORMAT_LABELS;
  tourney = signal<Tournament | undefined>(undefined);
  matches = signal<Match[]>([]);
  standings = signal<Standing[]>([]);
  busy = signal(false);
  error = signal('');
  notice = signal('');

  isCreator = computed(
    () => this.tourney()?.creatorNickname === this.auth.getCurrentUserNickname(),
  );
  missingResults = computed(() => this.matches().filter((m) => m.winner === null).length);
  tiedForFirst = computed(() => this.standings().filter((s) => s.position === 1).length > 1);

  ngOnInit(): void {
    this.run(of(null));
  }

  publish() {
    this.run(this.tourneyRest.publishTourney(this.id));
  }

  start() {
    this.run(this.tourneyRest.startTourney(this.id));
  }

  setResult({ match, winner }: MatchResult) {
    const voidsPlayoff = this.matches().some((m) => m.isPlayoff && m.round > match.round);
    if (
      voidsPlayoff &&
      !confirm('Changing this result deletes the playoff rounds after it. Continue?')
    ) {
      return;
    }
    this.run(this.tourneyRest.setMatchResult(this.id, match.matchId, winner));
  }

  finish() {
    if (
      !this.tiedForFirst() &&
      !confirm('Finish the tournament? Results can no longer be changed after this.')
    ) {
      return;
    }
    this.run(this.tourneyRest.finishTourney(this.id), ({ tourney }) =>
      this.notice.set(
        tourney.state === 'CLOSED'
          ? `${tourney.finalWinner} won the tournament.`
          : 'Teams are tied for first place, so a playoff round was added.',
      ),
    );
  }

  /** Runs a change and then loads the tournament again, also if it failed: it may be out of date. */
  private run(change: Observable<unknown>, done?: (data: TourneyData) => void) {
    this.busy.set(true);
    this.error.set('');
    this.notice.set('');

    change.pipe(switchMap(() => this.load())).subscribe({
      next: (data) => {
        this.show(data);
        done?.(data);
      },
      error: (err: HttpErrorResponse) => {
        this.error.set(err.error?.message ?? 'Something went wrong. Try again.');
        this.load().subscribe({
          next: (data) => this.show(data),
          error: () => this.busy.set(false),
        });
      },
    });
  }

  private load(): Observable<TourneyData> {
    return forkJoin({
      tourney: this.tourneyRest.getTourney(this.id),
      matches: this.tourneyRest.getMatches(this.id),
      standings: this.tourneyRest.getStandings(this.id),
    });
  }

  private show({ tourney, matches, standings }: TourneyData) {
    this.tourney.set(tourney);
    this.matches.set(matches);
    this.standings.set(standings);
    this.busy.set(false);
  }
}
