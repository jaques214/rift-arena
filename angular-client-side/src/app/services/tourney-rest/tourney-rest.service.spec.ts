import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { TourneyRestService } from './tourney-rest.service';

describe('TourneyRestService', () => {
  let service: TourneyRestService;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(TourneyRestService);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });
});
