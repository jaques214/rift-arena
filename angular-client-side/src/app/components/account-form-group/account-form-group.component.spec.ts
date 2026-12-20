import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { type ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { AccountFormGroupComponent } from './account-form-group.component';

describe('AccountFormGroupComponent', () => {
  let component: AccountFormGroupComponent;
  let fixture: ComponentFixture<AccountFormGroupComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AccountFormGroupComponent],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    }).compileComponents();
  });

  beforeEach(() => {
    fixture = TestBed.createComponent(AccountFormGroupComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
