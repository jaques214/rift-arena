import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { type ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { ManageTourneyComponent } from './manage-tourney.component';

describe('ManageTourneyComponent', () => {
  let component: ManageTourneyComponent;
  let fixture: ComponentFixture<ManageTourneyComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ManageTourneyComponent],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    }).compileComponents();
  });

  beforeEach(() => {
    fixture = TestBed.createComponent(ManageTourneyComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
