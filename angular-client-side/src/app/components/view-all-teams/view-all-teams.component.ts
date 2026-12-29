import { NgOptimizedImage } from '@angular/common';
import { Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { RouterLink } from '@angular/router';
import type { Team } from '@models/team';
import { TeamRestService } from '@services/team-rest/team-rest.service';
import { UserRestService } from '@services/user-rest/user-rest.service';
import { getRankIcon } from '@src/app/shared/utils';
import { environment } from '@src/environments/environment';
import { map, type Observable } from 'rxjs';
import { NavBarComponent } from '@components/nav-bar/nav-bar.component';

@Component({
  selector: 'app-view-all-teams',
  templateUrl: './view-all-teams.component.html',
  styleUrls: ['./view-all-teams.component.css'],
  imports: [NavBarComponent, MatButtonModule, RouterLink, NgOptimizedImage],
})
export class ViewAllTeamsComponent {
  private userService = inject(UserRestService);
  private teamService = inject(TeamRestService);

  nickname = toSignal(this.userService.getUser().pipe(map(user => user.teamTag || '')));
  allTeams = toSignal(this.teamService.getTeams(), { initialValue: [] });
  
  // the user's own team
  team = computed(() => this.allTeams().find(team => team.tag === this.nickname()));

  // all teams, except the user's own team
  teams = computed(() => this.allTeams().filter(team => team.tag !== this.nickname()));
  //searchText!: string;

  /* ngOnInit(): void {
    this.userService.getUser().subscribe((user) => {
      const nickname = user.teamTag;
      console.log("User's team tag: ", nickname);
      if (nickname === null) return; // user is not in a team, so we don't need to do anything

      this.getTeams().subscribe((data: Team[]) => {
        this.teams.set(data);

        this.getTeam(nickname).subscribe((team) => {
          this.team.set(team);
          this.removeItemOnce(team);
        });
      });
    });
  } */

  recursiveDivideBy2(n: number): number {
    if (n === 1) return 1;
    return this.recursiveDivideBy2(n / 2);
  }

  calculateStages(): number {
    //return this.recursiveDivideBy2(this.allTeams().length);
    let count = 0;
    let n = this.allTeams().length;
    while (n !== 1) {
      n = n / 2;
      count++;
    }
    console.log(n);
    return count;
  }

  getTeam(tag: string): Observable<Team> {
    return this.teamService.getTeam(tag);
  }

  getClass() {
    console.log('team poster: ', this.team(), this.team()?.poster);
    if (this.team() === undefined) return 'none';
    return this.team()?.poster === null ? 'none' : 'caption';
  }

  public createImgPath = (serverPath: string) => {
    return serverPath !== undefined
      ? `${environment.apiUrl}/Resources/Images/${serverPath}`
      : 'assets/images/image_placeholder.png';
  };

  getTeams(): Observable<Team[]> {
    return this.teamService.getTeams();
  }

  getTeamSize() {
    return this.allTeams().length;
  }

  getRank(key: string) {
    return getRankIcon(key);
  }
}
