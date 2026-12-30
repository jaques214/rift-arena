import { NgClass } from '@angular/common';
import { Component, inject, type OnInit } from '@angular/core';
import {
  FormControl,
  FormGroup,
  FormsModule,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { dateValidator } from '@src/app/CustomValidator';
import { FORMAT_LABELS, type Tournament } from '@src/app/models/tournament';
import { TourneyRestService } from '@src/app/services/tourney-rest/tourney-rest.service';
import { RANK_LIST } from '@src/app/shared/utils';
import { first, type Observable } from 'rxjs';
import { NavBarComponent } from '../nav-bar/nav-bar.component';
import { UploadComponent, type UploadResponse } from '../upload/upload.component';

@Component({
  selector: 'app-edit-tournament',
  templateUrl: './edit-tournament.component.html',
  styleUrls: ['./edit-tournament.component.css'],
  imports: [NavBarComponent, FormsModule, ReactiveFormsModule, NgClass, UploadComponent],
})
export class EditTournamentComponent implements OnInit {
  private router = inject(Router);
  private route = inject(ActivatedRoute);
  private tourneyRest = inject(TourneyRestService);
  id = this.route.snapshot.params['id'];

  form!: FormGroup;
  tourney!: Tournament;
  filename!: string;
  response!: UploadResponse;
  ranks: string[] = RANK_LIST;
  readonly formats = Object.entries(FORMAT_LABELS);

  ngOnInit(): void {
    this.getTourney(this.id).subscribe({
      next: (tourney) => {
        this.tourney = tourney;
        this.form.patchValue({ format: tourney.format });
      },
      error: () => this.router.navigate(['']),
    });

    this.form = new FormGroup({
      tourneyName: new FormControl(null, [
        Validators.required,
        Validators.pattern('^([A-Z]{1}[A-Za-z]+(([ ]{0,1}[A-Za-z])+[a-z]*)*)$'),
      ]),
      description: new FormControl(null),
      format: new FormControl(null),
      maxTeams: new FormControl(null),
      rank: new FormControl(null),
      dateTourney: new FormControl(null, [Validators.required, dateValidator()]),
    });
  }

  public uploadFinished = (event: UploadResponse) => {
    this.response = event;
    this.filename = this.response.dbPath;
  };

  getFileName(): string {
    return this.filename !== undefined
      ? this.filename
      : 'No file uploaded yet. Image in JPEG, PNG or GIF format and less than 10MB';
  }

  getTourney(id: number): Observable<Tournament> {
    return this.tourneyRest.getTourney(id);
  }

  isEnable(): boolean {
    return !(
      !this.form.get('tourneyName')?.valid ||
      this.form.get('maxTeams')?.value == null ||
      this.form.get('description')?.value == null ||
      this.form.get('rank')?.value == null ||
      !this.form.get('dateTourney')?.valid ||
      this.filename === undefined
    );
  }

  save() {
    if (this.isEnable()) {
      const y: number = this.form.get('maxTeams')?.value;
      const name: string = this.form.get('tourneyName')?.value;
      const description: string = this.form.get('description')?.value;
      const rank: string = this.form.get('rank')?.value;
      const date: string = this.form.get('dateTourney')?.value;

      this.tourneyRest
        .updateTourney(
          {
            Name: name,
            Format: this.form.get('format')?.value,
            MaxTeams: y,
            Description: description,
            Rank: rank,
            date: date,
            Poster: this.filename,
          },
          this.id,
        )
        .pipe(first())
        .subscribe(() => {
          alert('Atualizado com sucesso.');
          window.location.href = '/';
        });
    }
  }
}
