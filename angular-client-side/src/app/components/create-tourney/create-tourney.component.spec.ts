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
});
