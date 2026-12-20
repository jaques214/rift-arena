import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { type ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { ViewTourneyComponent } from './view-tourney.component';

describe('ViewTourneyComponent', () => {
  let component: ViewTourneyComponent;
  let fixture: ComponentFixture<ViewTourneyComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ViewTourneyComponent],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    }).compileComponents();
  });

  beforeEach(() => {
    fixture = TestBed.createComponent(ViewTourneyComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
