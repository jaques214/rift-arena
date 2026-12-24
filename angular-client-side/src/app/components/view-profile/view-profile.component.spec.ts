import { provideHttpClient } from '@angular/common/http';
import { type ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import type { User } from '@models/user';
import { UserRestService } from '@services/user-rest/user-rest.service';
import { of, Subject } from 'rxjs';

import { ViewProfileComponent } from './view-profile.component';

describe('ViewProfileComponent', () => {
  let component: ViewProfileComponent;
  let fixture: ComponentFixture<ViewProfileComponent>;
  let userSubject: Subject<User>;

  beforeEach(async () => {
    userSubject = new Subject<User>();
    await TestBed.configureTestingModule({
      imports: [ViewProfileComponent],
      providers: [
        provideHttpClient(),
        provideRouter([]),
        {
          provide: UserRestService,
          // getRequests: the nav bar calls it when a login token is in localStorage.
          useValue: { getUser: () => userSubject.asObservable(), getRequests: () => of([]) },
        },
      ],
    }).compileComponents();
  });

  beforeEach(() => {
    fixture = TestBed.createComponent(ViewProfileComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should update the user signal when the profile request emits', () => {
    userSubject.next({ nickname: 'player', teamTag: null });

    expect(component.user().nickname).toBe('player');
  });
});
