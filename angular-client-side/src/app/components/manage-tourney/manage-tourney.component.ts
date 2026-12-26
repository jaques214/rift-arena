import { STEPPER_GLOBAL_OPTIONS } from '@angular/cdk/stepper';
import { Component, inject, type OnInit, signal } from '@angular/core';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatRadioModule } from '@angular/material/radio';
import { MatStepperModule } from '@angular/material/stepper';
import { NavBarComponent } from '@components/nav-bar/nav-bar.component';
import type { Team } from '@models/team';
import { TeamRestService } from '@services/team-rest/team-rest.service';
import type { Observable } from 'rxjs';

interface Stage {
  value: string;
  viewValue: string;
}

type RadioGroupType = {
  v: string;
};

@Component({
  selector: 'app-manage-tourney',
  templateUrl: './manage-tourney.component.html',
  styleUrls: ['./manage-tourney.component.css'],
  providers: [
    {
      provide: STEPPER_GLOBAL_OPTIONS,
      useValue: { showError: true },
    },
  ],
  imports: [
    NavBarComponent,
    MatRadioModule,
    MatStepperModule,
    FormsModule,
    ReactiveFormsModule,
    MatFormFieldModule,
    MatInputModule,
    MatButtonModule,
  ],
})
export class ManageTourneyComponent implements OnInit {
  private formBuilder = inject(FormBuilder);
  private teamService = inject(TeamRestService);

  stages: Stage[] = [
    { value: '1', viewValue: 'Stage1' },
    { value: '2', viewValue: 'Stage2' },
    { value: '3', viewValue: 'StageN' },
  ];

  radioButton: { value: string[] }[] = [
    { value: ['team1', 'team2'] },
    { value: ['team3', 'team4'] },
    { value: ['team5', 'team6'] },
  ];
  teams = signal<Team[]>([]);
  radioGroup: RadioGroupType[] = [{ v: 'abc' }, { v: 'xas' }, { v: 'asd' }];

  s: number = this.stages.length - 1;
  selectedStage = this.stages[0].value;
  firstFormGroup = this.formBuilder.group({
    firstCtrl: ['', Validators.required],
  });
  secondFormGroup = this.formBuilder.group({
    secondCtrl: ['', Validators.required],
  });

  ngOnInit(): void {
    this.getTeams().subscribe((data: Team[]) => {
      this.teams.set(data);
    });
  }

  // array n radio_group

  // getValue(event: MatRadioChange) {
  //   console.log(event.value);
  // }

  getTeams(): Observable<Team[]> {
    return this.teamService.getTeams();
  }

  getAllValues() {
    const results: string[] = [];

    this.radioGroup.forEach((result: RadioGroupType) => {
      results.push(result.v);
    });
  }
}
