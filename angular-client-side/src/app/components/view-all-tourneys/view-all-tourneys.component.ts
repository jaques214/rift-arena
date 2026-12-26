import { NgOptimizedImage } from '@angular/common';
import { Component, inject, type OnInit, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { RouterLink } from '@angular/router';
import type { State, Tournament } from '@models/tournament';
import { TourneyRestService } from '@services/tourney-rest/tourney-rest.service';
import { environment } from '@src/environments/environment';
import { NavBarComponent } from '../nav-bar/nav-bar.component';

@Component({
  selector: 'app-view-all-tourneys',
  templateUrl: './view-all-tourneys.component.html',
  styleUrls: ['./view-all-tourneys.component.css'],
  imports: [NavBarComponent, MatButtonModule, RouterLink, NgOptimizedImage],
})
export class ViewAllTourneysComponent implements OnInit {
  private tourneyRestService = inject(TourneyRestService);

  tournaments = signal<Tournament[]>([]);

  ngOnInit(): void {
    this.getTournaments().subscribe((data: Tournament[]) => {
      this.tournaments.set(data);
    });
  }

  getColor(state: State): string {
    return this.getState(state) === 'Online' ? 'green' : 'red';
  }

  clickEvent(id: number) {
    return `/view-tourney/${id}`;
  }

  getState(state: State): string {
    return state === 'NOT_PUBLISHED' ? 'Online' : 'Offline';
  }

  public createImgPath = (serverPath: string) => {
    const base_path = `${environment.apiUrl}/Resources/Images/`;
    return `${base_path}/${serverPath === null || serverPath === undefined ? 'image_placeholder.png' : serverPath}`;
  };

  getTournaments() {
    return this.tourneyRestService.getTourneys();
  }
}
