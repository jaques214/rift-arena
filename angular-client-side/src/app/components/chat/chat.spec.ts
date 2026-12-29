import { type ComponentFixture, TestBed } from '@angular/core/testing';
import { AuthService } from '@services/auth/auth.service';
import {
  type ChatEvent,
  type ChatMessage,
  RealtimeChatService,
} from '@services/chat/realtime-chat';
import { of, Subject } from 'rxjs';

import { Chat } from './chat';

const message = (id: string, name: string, text: string): ChatMessage => ({
  id,
  roomId: 'team:12',
  sender: { id: name, name },
  text,
  timestamp: Number(id.split('-')[0]),
});

describe('Chat', () => {
  let component: Chat;
  let fixture: ComponentFixture<Chat>;
  let events: Subject<ChatEvent>;
  let chat: jasmine.SpyObj<RealtimeChatService>;

  beforeEach(async () => {
    events = new Subject();
    chat = jasmine.createSpyObj<RealtimeChatService>('RealtimeChatService', [
      'events',
      'history',
      'send',
    ]);
    chat.events.and.returnValue(events);
    chat.history.and.returnValue(
      of({ messages: [message('1-0', 'bob', 'hi')], nextCursor: '1-0' }),
    );

    await TestBed.configureTestingModule({
      imports: [Chat],
      providers: [
        { provide: RealtimeChatService, useValue: chat },
        { provide: AuthService, useValue: { getCurrentUserNickname: () => 'alice' } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(Chat);
    fixture.componentRef.setInput('roomId', 12);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
    expect(chat.events).toHaveBeenCalledWith([{ type: 'team', id: 12 }]);
  });

  it('loads history when the stream opens and appends live messages once', () => {
    events.next({ event: 'stream.open' });
    const live = message('2-0', 'alice', 'yo');
    events.next({ channel: 'team:12', event: 'room.message', data: live });
    events.next({ channel: 'team:12', event: 'room.message', data: live });
    fixture.detectChanges();

    expect(component.status()).toBe('live');
    expect(component.messages().map((m) => m.text)).toEqual(['hi', 'yo']);
    expect(component.nextCursor()).toBe('1-0');
    expect(fixture.nativeElement.querySelectorAll('.message.mine').length).toBe(1);
  });

  it('shows disconnected while the chat server is down, and live once it is back', () => {
    events.next({ event: 'stream.unavailable' });
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('.status').textContent.trim()).toBe('Disconnected');

    events.next({ event: 'stream.open' });
    expect(component.status()).toBe('live');
  });

  it('shows the room as closed when it is deleted', () => {
    events.next({ channel: 'team:12', event: 'room.deleted', data: { roomId: 'team:12' } });
    expect(component.status()).toBe('closed');
  });
});
