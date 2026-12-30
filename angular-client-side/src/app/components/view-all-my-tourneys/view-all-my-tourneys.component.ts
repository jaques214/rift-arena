import { Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { TourneyRestService } from '@services/tourney-rest/tourney-rest.service';
import { catchError, of } from 'rxjs';
import { NavBarComponent } from '../nav-bar/nav-bar.component';

@Component({
  selector: 'app-view-all-my-tourneys',
  templateUrl: './view-all-my-tourneys.component.html',
  styleUrls: ['./view-all-my-tourneys.component.css'],
  imports: [NavBarComponent, RouterLink],
})
export class ViewAllMyTourneysComponent {
  private tourneyService = inject(TourneyRestService);

  userTourneys = toSignal(
    this.tourneyService.getUserTourneys().pipe(
      catchError((err) => {
        console.error(err);
        return of([]);
      }),
    ),
    { initialValue: [] },
  );
}
