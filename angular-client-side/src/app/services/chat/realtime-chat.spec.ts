import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { type ChatEvent, RealtimeChatService } from './realtime-chat';

describe('RealtimeChatService', () => {
  let service: RealtimeChatService;
  let http: HttpTestingController;
  const isTicket = (req: { url: string }) => req.url.endsWith('/stream/ticket');

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(RealtimeChatService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => jasmine.clock().uninstall());

  it('reports the server as unavailable and keeps retrying', () => {
    jasmine.clock().install();
    const events: ChatEvent[] = [];
    const sub = service.events([{ type: 'team', id: 12 }]).subscribe((e) => events.push(e));

    http.expectOne(isTicket).error(new ProgressEvent('error'));
    expect(events).toEqual([{ event: 'stream.unavailable' }]);

    jasmine.clock().tick(2000);
    http.expectOne(isTicket);
    sub.unsubscribe();
  });

  it('errors for good when the user is not a member', () => {
    const events: ChatEvent[] = [];
    let status = 0;
    service.events([{ type: 'team', id: 12 }]).subscribe({
      next: (e) => events.push(e),
      error: (err) => (status = err.status),
    });

    http.expectOne(isTicket).flush(null, { status: 403, statusText: 'Forbidden' });
    expect(events).toEqual([]);
    expect(status).toBe(403);
  });
});
