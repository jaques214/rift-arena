import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { type ComponentFixture, TestBed } from '@angular/core/testing';
import { FormControl, FormGroup } from '@angular/forms';
import { provideRouter } from '@angular/router';
import type { User } from '@models/user';

import { SharedFormFieldComponent } from './shared-form-field.component';

describe('SharedFormFieldComponent', () => {
  let component: SharedFormFieldComponent;
  let fixture: ComponentFixture<SharedFormFieldComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [SharedFormFieldComponent],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    }).compileComponents();
  });

  beforeEach(() => {
    fixture = TestBed.createComponent(SharedFormFieldComponent);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('input', {
      id: 'nickname',
      name: 'nickname',
      type: 'text',
      label: 'Nickname',
      placeholder: 'Enter nickname',
      iconLabel: 'account circle icon',
      icon: 'account_circle',
    });
    fixture.componentRef.setInput('value', '');
    fixture.componentRef.setInput('inputUser', { nickname: 'alice', teamTag: null } satisfies User);
    fixture.componentRef.setInput('authForm', new FormGroup({ nickname: new FormControl('') }));
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
