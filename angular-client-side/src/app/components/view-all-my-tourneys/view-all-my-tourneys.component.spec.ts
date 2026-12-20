import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { type ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { ViewAllMyTourneysComponent } from './view-all-my-tourneys.component';

describe('ViewAllMyTourneysComponent', () => {
  let component: ViewAllMyTourneysComponent;
  let fixture: ComponentFixture<ViewAllMyTourneysComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ViewAllMyTourneysComponent],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    }).compileComponents();
  });

  beforeEach(() => {
    fixture = TestBed.createComponent(ViewAllMyTourneysComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
