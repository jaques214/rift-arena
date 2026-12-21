import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from '@src/environments/environment';

import { RealtimeChatService, roomName } from './realtime-chat';

describe('RealtimeChatService', () => {
  let service: RealtimeChatService;
  let http: HttpTestingController;
  const base = `${environment.chatUrl}/api/v1`;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(RealtimeChatService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('names rooms like the chat API', () => {
    expect(roomName({ type: 'team', id: 12 })).toBe('team:12');
  });

  it('pages history with before and limit', () => {
    service.history({ type: 'team', id: 12 }, '1700000000000-0').subscribe();
    const req = http.expectOne((r) => r.url === `${base}/rooms/team/12/messages`);
    expect(req.request.params.get('before')).toBe('1700000000000-0');
    expect(req.request.params.get('limit')).toBe('50');
    req.flush({ messages: [], nextCursor: null });
  });

  it('posts messages as { text }', () => {
    service.send({ type: 'match', id: 7 }, 'gg').subscribe();
    const req = http.expectOne(`${base}/rooms/match/7/messages`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ text: 'gg' });
    req.flush({ message: {} });
  });

  it('asks for a ticket for the room names and stops on 403', () => {
    let error: unknown;
    service.events([{ type: 'team', id: 12 }]).subscribe({ error: (e) => (error = e) });
    const req = http.expectOne(`${base}/stream/ticket`);
    expect(req.request.body).toEqual({ rooms: ['team:12'] });
    req.flush({ error: 'Not a member' }, { status: 403, statusText: 'Forbidden' });
    expect(error).toBeTruthy();
  });
});
