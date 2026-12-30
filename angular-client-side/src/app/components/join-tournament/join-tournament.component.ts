import { SelectionModel } from '@angular/cdk/collections';
import { NgClass } from '@angular/common';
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
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatTableDataSource, MatTableModule } from '@angular/material/table';
import { NavBarComponent } from '@components/nav-bar/nav-bar.component';
import type { Team } from '@models/team';
import type { Tournament } from '@models/tournament';
import type { User } from '@models/user';
import { TeamRestService } from '@services/team-rest/team-rest.service';
import { TourneyRestService } from '@services/tourney-rest/tourney-rest.service';
import { UserRestService } from '@services/user-rest/user-rest.service';
import { matchUser } from '@src/app/confirmed.validator';
import type { Observable } from 'rxjs';

export interface PeriodicElement {
  name: string;
}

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
    MatTableModule,
    MatCheckboxModule,
  ],
})
export class JoinTournamentComponent implements OnInit {
  private tournamentRestService = inject(TourneyRestService);
  private teamRestService = inject(TeamRestService);
  private userRestService = inject(UserRestService);
  public formBuilder = inject(FormBuilder);

  tourney = signal<Tournament | undefined>(undefined);
  teams: Team[] = [];
  selectedTeam?: Team;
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
  ELEMENT_DATA: PeriodicElement[] = [];
  dataSource = signal(new MatTableDataSource<PeriodicElement>());
  displayedColumns: string[] = ['select', 'name'];
  errorMessage = signal('');
  selection = new SelectionModel<PeriodicElement>(true, []);

  ngOnInit(): void {
    this.getUser().subscribe((user) => {
      this.userNickname = user.nickname ?? '';
    });

    this.getTeams().subscribe((data) => {
      this.teams = data;
      this.populateTable();
      this.dataSource.set(new MatTableDataSource<PeriodicElement>(this.ELEMENT_DATA));
    });

    this.getTournaments().subscribe((data) => {
      this.tournaments = data;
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

  populateTable() {
    const tam = this.teams.length;
    for (let index = 0; index < tam; index++) {
      this.ELEMENT_DATA[index] = {
        name: this.teams[index].name,
      };
    }
  }

  /** Whether the number of selected elements matches the total number of rows. */
  isAllSelected() {
    const numSelected = this.selection.selected.length;
    const numRows = this.dataSource().data.length;
    return numSelected === numRows;
  }

  /** Selects all rows if they are not all selected; otherwise clear selection. */
  masterToggle() {
    if (this.isAllSelected()) {
      this.selection.clear();
      return;
    }

    this.selection.select(...this.dataSource().data);
  }

  /** The label for the checkbox on the passed row */
  checkboxLabel(row?: PeriodicElement): string {
    if (!row) {
      return `${this.isAllSelected() ? 'deselect' : 'select'} all`;
    }
    return `${this.selection.isSelected(row) ? 'deselect' : 'select'} row ${row.name + 1}`;
  }

  populateTourneys() {
    this.selectedTeam = this.teams.find((team) => (team.name = this.selection.selected[0]?.name));
    const members = this.selectedTeam?.members ?? [];
    if (members.length === 0) return;
    
    this.tournaments.forEach((element: Tournament) => {
      const linkedAccount = members.find(user => user.nickname === this.selectedTeam?.teamLeader)?.linkedAccount
      if (element.region === linkedAccount?.region) {
        this.tourneysList.push(element.name);
        this.idList.push(element.tournamentId);
      }
    });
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
    this.selectedTeam = this.teams.find((team) => (team.name = this.selection.selected[0]?.name));
    this.tournamentRestService.addTeam(id, nickname).subscribe({
      next: () => {
        this.getUser().subscribe((user) => {
          this.userNickname = user.nickname ?? '';
        });
      },
      error: () => {
        if (this.tourney()?.rank !== this.selectedTeam?.rank) {
          this.errorMessage.set('The tournament rank must correspond to team rank.');
        }
      },
    });
  }
}
