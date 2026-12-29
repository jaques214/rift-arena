import { isPlatformBrowser } from '@angular/common';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject, PLATFORM_ID } from '@angular/core';
import { environment } from '@src/environments/environment';
import {
  catchError,
  concat,
  EMPTY,
  Observable,
  of,
  retry,
  switchMap,
  throwError,
  timer,
} from 'rxjs';

export type ChatRoomType = 'team' | 'match';

/** A chat room: one team's chat or one match's chat, keyed by RiftArena's id. */
export type ChatRoom = { type: ChatRoomType; id: string | number };

export type ChatMessage = {
  /** Increases over time; pass it as `before` to page back. */
  id: string;
  /** Room name, e.g. "team:12". */
  roomId: string;
  sender: { id: string; name: string };
  text: string;
  /** Epoch milliseconds. */
  timestamp: number;
};

export type ChatHistory = { messages: ChatMessage[]; nextCursor: string | null };

export type ChatEvent =
  /** Emitted locally each time the stream (re)connects: refetch history then. */
  | { event: 'stream.open' }
  /** Emitted locally when the stream drops, just before it reconnects. */
  | { event: 'stream.lost' }
  /** Emitted locally on each failed attempt to reach the chat server. */
  | { event: 'stream.unavailable' }
  | { channel: string; event: 'room.message'; data: ChatMessage }
  | { channel: string; event: 'room.members'; data: { roomId: string; members: string[] } }
  | { channel: string; event: 'room.deleted'; data: { roomId: string } };

export const roomName = (room: ChatRoom) => `${room.type}:${room.id}`;

/** Not worth retrying: bad token, not a member, or no such room. */
const isFatal = (err: unknown) =>
  err instanceof HttpErrorResponse && [400, 401, 403, 404].includes(err.status);

/** The chat server isn't running: no response, or a proxy answering for it. */
const isUnavailable = (err: unknown) =>
  err instanceof HttpErrorResponse && [0, 502, 503, 504].includes(err.status);

@Injectable({
  providedIn: 'root',
})
export class RealtimeChatService {
  private http = inject(HttpClient); // jwtInterceptor adds the Bearer header
  private isBrowser = isPlatformBrowser(inject(PLATFORM_ID));
  private base = `${environment.chatUrl}/api/v1`;

  /** A page of messages, oldest first. Pass `nextCursor` as `before` for older ones. */
  history(room: ChatRoom, before?: string, limit = 50) {
    const params: Record<string, string | number> = { limit };
    if (before) params['before'] = before;
    return this.http.get<ChatHistory>(`${this.roomUrl(room)}/messages`, { params });
  }

  send(room: ChatRoom, text: string) {
    return this.http.post<{ message: ChatMessage }>(`${this.roomUrl(room)}/messages`, { text });
  }

  /**
   * Live events for up to 10 rooms. Reconnects with a fresh ticket when the
   * stream drops, and errors for good on 401/403/404 (e.g. removed from the room).
   */
  events(rooms: ChatRoom[]): Observable<ChatEvent> {
    if (!this.isBrowser) return EMPTY; // RiftArena uses @angular/ssr

    return this.http
      .post<{ ticket: string }>(`${this.base}/stream/ticket`, { rooms: rooms.map(roomName) })
      .pipe(
        switchMap(({ ticket }) => this.stream(ticket)),
        catchError((err) => {
          const failed = throwError(() => err);
          return isUnavailable(err)
            ? concat(of<ChatEvent>({ event: 'stream.unavailable' }), failed)
            : failed;
        }),
        retry({
          delay: (err) => (isFatal(err) ? throwError(() => err) : timer(2000)),
        }),
      );
  }

  private stream(ticket: string) {
    return new Observable<ChatEvent>((sub) => {
      const es = new EventSource(`${this.base}/stream?ticket=${encodeURIComponent(ticket)}`);
      es.onopen = () => sub.next({ event: 'stream.open' });
      es.onmessage = (e) => sub.next(JSON.parse(e.data));
      // Tickets are single-use, so never let EventSource reconnect by itself.
      es.onerror = () => {
        es.close();
        sub.next({ event: 'stream.lost' });
        sub.error(new Error('chat stream lost'));
      };
      return () => es.close();
    });
  }

  private roomUrl(room: ChatRoom) {
    return `${this.base}/rooms/${room.type}/${encodeURIComponent(String(room.id))}`;
  }
}
