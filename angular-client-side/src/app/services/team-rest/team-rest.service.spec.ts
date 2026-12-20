import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { TeamRestService } from './team-rest.service';

describe('TeamRestService', () => {
  let service: TeamRestService;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(TeamRestService);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });
});
