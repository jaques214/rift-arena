import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { type ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { EditTournamentComponent } from './edit-tournament.component';

describe('EditTournamentComponent', () => {
  let component: EditTournamentComponent;
  let fixture: ComponentFixture<EditTournamentComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [EditTournamentComponent],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    }).compileComponents();
  });

  beforeEach(() => {
    fixture = TestBed.createComponent(EditTournamentComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('fills the form with the tournament and enables saving without a new poster', async () => {
    expect(component.isEnable()).toBeFalse();

    const http = TestBed.inject(HttpTestingController);
    http
      .expectOne((req) => req.method === 'GET')
      .flush({
        name: 'Torneio 1',
        description: 'Este torneio',
        format: 'ROUND_ROBIN',
        maxTeams: 8,
        rank: 'GOLD',
        date: '2999-01-01T10:00:00',
        poster: 'poster.png',
      });
    await fixture.whenStable();
    fixture.detectChanges();

    const input: HTMLInputElement = fixture.nativeElement.querySelector('#formGroupTourneyName');
    expect(input.value).toBe('Torneio 1');
    expect(component.form().value.dateTourney).toBe('2999-01-01T10:00');
    expect(component.isEnable()).toBeTrue();

    component.save();
    const { body } = http.expectOne((req) => req.method === 'PUT').request;
    expect(JSON.parse(body)).toEqual({
      Name: 'Torneio 1',
      Format: 'ROUND_ROBIN',
      MaxTeams: 8,
      Description: 'Este torneio',
      Rank: 'GOLD',
      date: '2999-01-01T10:00',
    });

    component.form().patchValue({ tourneyName: '' });
    expect(component.isEnable()).toBeFalse();
  });
});
