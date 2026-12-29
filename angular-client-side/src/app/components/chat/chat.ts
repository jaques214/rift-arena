import { DatePipe, isPlatformBrowser } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import {
  afterNextRender,
  Component,
  computed,
  type ElementRef,
  effect,
  Injector,
  inject,
  input,
  PLATFORM_ID,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { AuthService } from '@services/auth/auth.service';
import {
  type ChatEvent,
  type ChatMessage,
  type ChatRoom,
  type ChatRoomType,
  RealtimeChatService,
  roomName,
} from '@services/chat/realtime-chat';

type ChatStatus = 'connecting' | 'live' | 'reconnecting' | 'disconnected' | 'closed' | 'error';

const MAX_LENGTH = 2000;

/** Message ids are Redis stream ids ("<ms>-<seq>"): compare them numerically. */
function compareIds(a: string, b: string) {
  const [aMs, aSeq] = a.split('-').map(Number);
  const [bMs, bSeq] = b.split('-').map(Number);
  return aMs - bMs || aSeq - bSeq;
}

function errorText(err: unknown) {
  if (err instanceof HttpErrorResponse) {
    if (err.status === 401) return 'Sign in to use the chat.';
    if (err.status === 403) return "You're not a member of this chat.";
    if (err.status === 404) return "This chat isn't open yet.";
    if (err.status === 0) return "Can't reach the chat server.";
    return err.error?.error ?? 'Something went wrong.';
  }
  return 'Something went wrong.';
}

/**
 * A team's or match's chat room:
 * <app-chat type="team" [roomId]="team.teamId" />
 */
@Component({
  selector: 'app-chat',
  imports: [DatePipe, MatButtonModule, MatIconModule],
  templateUrl: './chat.html',
  styleUrl: './chat.css',
})
export class Chat {
  private chat = inject(RealtimeChatService);
  private auth = inject(AuthService);
  private injector = inject(Injector);
  private isBrowser = isPlatformBrowser(inject(PLATFORM_ID));

  readonly type = input<ChatRoomType>('team');
  readonly roomId = input.required<string | number>();
  readonly title = input('Team Chat');

  readonly room = computed<ChatRoom>(() => ({ type: this.type(), id: this.roomId() }));
  readonly messages = signal<ChatMessage[]>([]);
  readonly nextCursor = signal<string | null>(null);
  readonly status = signal<ChatStatus>('connecting');
  readonly error = signal<string | null>(null);
  readonly draft = signal('');
  readonly sending = signal(false);
  readonly loadingOlder = signal(false);
  readonly isActive = signal(false);

  readonly me = this.auth.getCurrentUserNickname();
  readonly maxLength = MAX_LENGTH;
  readonly canSend = computed(
    () =>
      this.status() !== 'closed' &&
      this.status() !== 'error' &&
      !this.sending() &&
      this.draft().trim().length > 0,
  );

  private list = viewChild<ElementRef<HTMLElement>>('list');

  constructor() {
    effect((onCleanup) => {
      const room = this.room();
      untracked(() => this.reset());
      if (!this.isBrowser) return;

      const sub = this.chat.events([room]).subscribe({
        next: (event) => this.onEvent(room, event),
        error: (err) => {
          this.status.set('error');
          this.error.set(errorText(err));
        },
      });
      onCleanup(() => sub.unsubscribe());
    });
  }

  isMine(message: ChatMessage) {
    return message.sender.name === this.me;
  }

  /** Show the sender's name only on the first of their consecutive messages. */
  startsGroup(index: number) {
    const all = this.messages();
    return index === 0 || all[index - 1].sender.id !== all[index].sender.id;
  }

  onInput(event: Event) {
    this.draft.set((event.target as HTMLTextAreaElement).value);
  }

  onKeydown(event: KeyboardEvent) {
    if (event.key === 'Enter' && !event.shiftKey) {
      event.preventDefault();
      this.send();
    }
  }

  send() {
    const text = this.draft().trim();
    if (!this.canSend()) return;

    const room = this.room();
    this.sending.set(true);
    this.chat.send(room, text).subscribe({
      next: ({ message }) => {
        this.draft.set('');
        this.sending.set(false);
        this.merge(room, [message], true);
      },
      error: (err) => {
        this.sending.set(false);
        this.error.set(errorText(err));
      },
    });
  }

  toggleChatWindow() {
    this.isActive.update((active) => !active);
  }

  loadOlder() {
    const before = this.nextCursor();
    const el = this.list()?.nativeElement;
    if (!before || this.loadingOlder()) return;

    const room = this.room();
    const heightBefore = el?.scrollHeight ?? 0;
    this.loadingOlder.set(true);
    this.chat.history(room, before).subscribe({
      next: ({ messages, nextCursor }) => {
        this.loadingOlder.set(false);
        this.nextCursor.set(nextCursor);
        this.merge(room, messages, false);
        // Keep the messages the user was reading where they were.
        afterNextRender(
          () => {
            if (el) el.scrollTop += el.scrollHeight - heightBefore;
          },
          { injector: this.injector },
        );
      },
      error: (err) => {
        this.loadingOlder.set(false);
        this.error.set(errorText(err));
      },
    });
  }

  private onEvent(room: ChatRoom, event: ChatEvent) {
    switch (event.event) {
      case 'stream.open':
        this.status.set('live');
        this.error.set(null);
        this.loadLatest(room);
        break;
      case 'stream.lost':
        this.status.set('reconnecting');
        break;
      case 'stream.unavailable':
        this.status.set('disconnected');
        break;
      case 'room.message':
        this.merge(room, [event.data], this.isMine(event.data));
        break;
      case 'room.deleted':
        this.status.set('closed');
        break;
    }
  }

  /** On every (re)connect: the stream doesn't replay what was missed. */
  private loadLatest(room: ChatRoom) {
    const firstLoad = this.messages().length === 0;
    this.chat.history(room).subscribe({
      next: ({ messages, nextCursor }) => {
        if (firstLoad) this.nextCursor.set(nextCursor);
        this.merge(room, messages, firstLoad);
      },
      error: (err) => this.error.set(errorText(err)),
    });
  }

  private merge(room: ChatRoom, incoming: ChatMessage[], forceScroll: boolean) {
    // Ignore late responses for a room this component has since left.
    if (roomName(room) !== roomName(this.room())) return;

    const byId = new Map(this.messages().map((m) => [m.id, m]));
    const before = byId.size;
    for (const m of incoming) byId.set(m.id, m);
    if (byId.size === before) return;

    const newest = this.messages().at(-1)?.id;
    this.messages.set([...byId.values()].sort((a, b) => compareIds(a.id, b.id)));

    const appended = newest === undefined || incoming.some((m) => compareIds(m.id, newest) > 0);
    if (appended && (forceScroll || this.nearBottom())) this.scrollToBottom();
  }

  private nearBottom() {
    const el = this.list()?.nativeElement;
    return !el || el.scrollHeight - el.scrollTop - el.clientHeight < 80;
  }

  private scrollToBottom() {
    afterNextRender(
      () => {
        const el = this.list()?.nativeElement;
        if (el) el.scrollTop = el.scrollHeight;
      },
      { injector: this.injector },
    );
  }

  private reset() {
    this.messages.set([]);
    this.nextCursor.set(null);
    this.status.set('connecting');
    this.error.set(null);
    this.draft.set('');
  }
}
