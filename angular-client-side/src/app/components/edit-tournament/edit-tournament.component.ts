import { NgClass } from '@angular/common';
import { Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import {
  FormControl,
  FormGroup,
  FormsModule,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { dateValidator, enumValidator } from '@src/app/CustomValidator';
import { FORMAT_LABELS, type Tournament } from '@src/app/models/tournament';
import { TourneyRestService } from '@src/app/services/tourney-rest/tourney-rest.service';
import { RANK_LIST } from '@src/app/shared/utils';
import { catchError, first, type Observable, of } from 'rxjs';
import { NavBarComponent } from '../nav-bar/nav-bar.component';
import { UploadComponent, type UploadResponse } from '../upload/upload.component';

@Component({
  selector: 'app-edit-tournament',
  templateUrl: './edit-tournament.component.html',
  styleUrls: ['./edit-tournament.component.css'],
  imports: [NavBarComponent, FormsModule, ReactiveFormsModule, NgClass, UploadComponent],
})
export class EditTournamentComponent {
  private router = inject(Router);
  private route = inject(ActivatedRoute);
  private tourneyRest = inject(TourneyRestService);
  id = this.route.snapshot.params['id'];

  tourney = toSignal(
    this.getTourney(this.id).pipe(
      catchError((err) => {
        console.error(err);
        this.router.navigate(['']);
        return of();
      }),
    ),
  );
  // Rebuilt with the tournament's values once it loads.
  form = computed(() => {
    const tourney = this.tourney();
    return new FormGroup({
      tourneyName: new FormControl(tourney?.name ?? null, [Validators.required]),
      description: new FormControl(tourney?.description ?? null, [
        Validators.required,
        Validators.maxLength(255),
      ]),
      format: new FormControl(tourney?.format ?? null, [
        Validators.required,
        enumValidator(Object.keys(FORMAT_LABELS)),
      ]),
      maxTeams: new FormControl(tourney?.maxTeams ?? null, [
        Validators.required,
        enumValidator([4, 8, 16]),
      ]),
      rank: new FormControl(tourney?.rank ?? null, [Validators.required, enumValidator(RANK_LIST)]),
      // datetime-local only accepts "yyyy-MM-ddTHH:mm".
      dateTourney: new FormControl(tourney ? String(tourney.date).slice(0, 16) : null, [
        Validators.required,
        dateValidator(),
      ]),
    });
  });
  filename?: string;
  response!: UploadResponse;
  ranks: string[] = RANK_LIST;
  readonly formats = Object.entries(FORMAT_LABELS);

  public uploadFinished = (event: UploadResponse) => {
    this.response = event;
    this.filename = this.response.dbPath;
  };

  getFileName(): string {
    return (
      this.filename ??
      this.tourney()?.poster ??
      'No file uploaded yet. Image in JPEG, PNG or GIF format and less than 10MB'
    );
  }

  getTourney(id: number): Observable<Tournament> {
    return this.tourneyRest.getTourney(id);
  }

  /** A new poster is optional: without one the server keeps the current image. */
  isEnable(): boolean {
    return this.form().valid;
  }

  save() {
    if (this.isEnable()) {
      const { tourneyName, description, format, maxTeams, rank, dateTourney } = this.form().value;

      this.tourneyRest
        .updateTourney(
          {
            Name: tourneyName,
            Format: format,
            MaxTeams: maxTeams,
            Description: description,
            Rank: rank,
            date: dateTourney,
            Poster: this.filename,
          },
          this.id,
        )
        .pipe(first())
        .subscribe(() => {
          alert('Atualizado com sucesso.');
          this.router.navigate(['/']);
        });
    }
  }
}
