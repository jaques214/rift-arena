import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { type ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { CreateTourneyComponent } from './create-tourney.component';

describe('CreateTourneyComponent', () => {
  let component: CreateTourneyComponent;
  let fixture: ComponentFixture<CreateTourneyComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CreateTourneyComponent],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    }).compileComponents();
  });

  beforeEach(() => {
    fixture = TestBed.createComponent(CreateTourneyComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('accepts every option the selects offer', () => {
    for (const name of ['format', 'maxTeams', 'rank', 'region']) {
      const select: HTMLSelectElement = fixture.nativeElement.querySelector(
        `select[formControlName="${name}"]`,
      );
      expect(select.options.length).toBeGreaterThan(0);
      for (let i = 0; i < select.options.length; i++) {
        select.selectedIndex = i;
        select.dispatchEvent(new Event('change'));
        expect(component.form.get(name)?.errors)
          .withContext(`${name}: ${select.options[i].text}`)
          .toBeNull();
      }
    }
    expect(component.form.get('maxTeams')?.value).toBe(16);
  });

  it('enables Create only when the whole form is valid and a poster is uploaded', () => {
    component.form.setValue({
      tourneyName: 'Torneio Exemplo',
      description: 'Este torneio',
      format: 'ROUND_ROBIN',
      maxTeams: 8,
      rank: 'GOLD',
      region: 'euw1',
      dateTourney: '2999-01-01T10:00',
    });
    expect(component.isEnable()).toBeFalse();

    component.filename = 'poster.png';
    expect(component.isEnable()).toBeTrue();

    component.form.patchValue({ description: 'a'.repeat(256) });
    expect(component.isEnable()).toBeFalse();
  });

  it('requires a rank and a region', () => {
    expect(component.form.get('rank')?.hasError('required')).toBeTrue();
    expect(component.form.get('region')?.hasError('required')).toBeTrue();
  });
});
