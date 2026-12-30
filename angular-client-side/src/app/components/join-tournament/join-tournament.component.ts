import { NgClass } from '@angular/common';
import type { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, type OnInit, signal } from '@angular/core';
import {
  FormBuilder,
  FormControl,
  FormGroup,
  FormsModule,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { NavBarComponent } from '@components/nav-bar/nav-bar.component';
import type { Team } from '@models/team';
import type { Tournament } from '@models/tournament';
import type { User } from '@models/user';
import { TeamRestService } from '@services/team-rest/team-rest.service';
import { TourneyRestService } from '@services/tourney-rest/tourney-rest.service';
import { UserRestService } from '@services/user-rest/user-rest.service';
import { matchUser } from '@src/app/confirmed.validator';
import { forkJoin, type Observable } from 'rxjs';

@Component({
  selector: 'app-join-tournament',
  templateUrl: './join-tournament.component.html',
  styleUrls: ['./join-tournament.component.css'],
  imports: [
    NavBarComponent,
    FormsModule,
    ReactiveFormsModule,
    MatFormFieldModule,
    NgClass,
    MatInputModule,
    MatButtonModule,
  ],
})
export class JoinTournamentComponent implements OnInit {
  private tournamentRestService = inject(TourneyRestService);
  private teamRestService = inject(TeamRestService);
  private userRestService = inject(UserRestService);
  public formBuilder = inject(FormBuilder);

  tourney = signal<Tournament | undefined>(undefined);
  /** The user's own team: the only one the server lets them register. */
  team = signal<Team | undefined>(undefined);
  userNickname!: string;
  user!: User;
  form = signal<FormGroup>(
    new FormGroup({
      tourneys: new FormControl(''),
    }),
  );
  isShow = true;
  tournaments: Tournament[] = [];
  tourneysList: string[] = [];
  idList: number[] = [];
  errorMessage = signal('');

  ngOnInit(): void {
    forkJoin({
      user: this.getUser(),
      teams: this.getTeams(),
      tournaments: this.getTournaments(),
    }).subscribe(({ user, teams, tournaments }) => {
      this.user = user;
      this.userNickname = user.nickname ?? '';
      this.team.set(teams.find((team) => team.tag === user.teamTag));
      this.tournaments = tournaments;
      this.populateTourneys();

      this.form.set(
        this.formBuilder.group(
          {
            tourneys: ['', Validators.required],
          },
          {
            validators: [matchUser('tourneys', this.tourneysList)],
          },
        ),
      );
    });
  }

  /** Lists the published tournaments in the region of the user's Riot account. */
  populateTourneys() {
    const region = this.user.linkedAccount?.region;
    if (!region) return;

    const joinable = this.tournaments.filter(
      (tourney) => tourney.state === 'PUBLISHED' && tourney.region === region,
    );
    this.tourneysList = joinable.map((tourney) => tourney.name);
    this.idList = joinable.map((tourney) => tourney.tournamentId);
  }

  selectTourney(value: string) {
    this.isShow = !this.isShow;
    const index = this.tourneysList.indexOf(value);
    const id = this.idList[index];

    this.getTournament(id).subscribe((tourney) => {
      this.tourney.set(tourney);
    });
  }

  getErrorMessage() {
    if (this.form().get('tourneys')?.hasError('required')) {
      return 'You must enter a value';
    }

    return this.form().get('tourneys')?.hasError('tourneys') ||
      this.form().get('tourneys')?.errors?.['matching']
      ? "This tournament doesn't exist."
      : '';
  }

  getTournaments() {
    return this.tournamentRestService.getTourneys();
  }

  getTournament(id: number) {
    return this.tournamentRestService.getTourney(id);
  }

  getTeams(): Observable<Team[]> {
    return this.teamRestService.getTeams();
  }

  getUser() {
    return this.userRestService.getUser();
  }

  addTeam(id: number, nickname: string) {
    this.errorMessage.set('');
    this.tournamentRestService.addTeam(id, nickname).subscribe({
      next: () => {
        this.getUser().subscribe((user) => {
          this.userNickname = user.nickname ?? '';
        });
      },
      error: (err: HttpErrorResponse) => {
        this.errorMessage.set(err.error?.message ?? 'Could not join the tournament.');
      },
    });
  }
}
