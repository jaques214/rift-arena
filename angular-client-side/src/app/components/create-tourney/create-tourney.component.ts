import { NgClass } from '@angular/common';
import { Component, inject, type OnInit } from '@angular/core';
import {
  FormControl,
  FormGroup,
  FormsModule,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { dateValidator, enumValidator } from '@app/CustomValidator';
import { RANK_LIST } from '@app/shared/utils';
import { FORMAT_LABELS, type Tournament } from '@models/tournament';
import { TourneyRestService } from '@services/tourney-rest/tourney-rest.service';
import type { Observable } from 'rxjs';
import { first } from 'rxjs/operators';
import { NavBarComponent } from '../nav-bar/nav-bar.component';
import { UploadComponent, type UploadResponse } from '../upload/upload.component';

@Component({
  selector: 'app-create-tourney',
  templateUrl: './create-tourney.component.html',
  styleUrls: ['./create-tourney.component.css'],
  imports: [NavBarComponent, FormsModule, ReactiveFormsModule, NgClass, UploadComponent],
})
export class CreateTourneyComponent implements OnInit {
  private tourneyRest = inject(TourneyRestService);

  form!: FormGroup;
  tourney!: Tournament;
  filename!: string;
  response!: UploadResponse;
  ranks: string[] = RANK_LIST;
  readonly formats = Object.entries(FORMAT_LABELS);

  regions: string[] = ['br1', 'eun1', 'euw1', 'jp1', 'kr', 'la1', 'la2', 'na1', 'oc1', 'ru', 'tr1'];

  ngOnInit(): void {
    this.form = new FormGroup({
      tourneyName: new FormControl(null, [
        Validators.required,
      ]),
      description: new FormControl(null, [Validators.required, Validators.maxLength(255)]),
      format: new FormControl('SINGLE_ELIMINATION', [
        Validators.required,
        enumValidator(Object.keys(FORMAT_LABELS)),
      ]),
      maxTeams: new FormControl(4, [Validators.required, enumValidator([4, 8, 16])]),
      rank: new FormControl(null, [Validators.required, enumValidator(RANK_LIST)]),
      region: new FormControl(null, [Validators.required, enumValidator(this.regions)]),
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
    return this.form.valid && this.filename !== undefined;
  }

  save() {
    if (this.isEnable()) {
      const y: number = this.form.get('maxTeams')?.value;
      const name: string = this.form.get('tourneyName')?.value;
      const description: string = this.form.get('description')?.value;
      const rank: string = this.form.get('rank')?.value;
      const region: string = this.form.get('region')?.value;
      const date: string = this.form.get('dateTourney')?.value;

      this.tourneyRest
        .createTourney({
          Name: name,
          Format: this.form.get('format')?.value,
          MaxTeams: y,
          Description: description,
          Rank: rank,
          Region: region,
          date: date,
          Poster: this.filename,
        })
        .pipe(first())
        .subscribe(() => {
          alert('Criado com sucesso.');
          window.location.href = '/';
        });
    }
  }
}
