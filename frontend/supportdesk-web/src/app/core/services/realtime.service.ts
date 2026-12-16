import { Injectable, effect, inject, signal } from '@angular/core';
import * as signalR from '@microsoft/signalr';
import { Subject } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ConversationSummary, Message } from '../models';
import { AuthService } from './auth.service';

export type ConnectionState = 'disconnected' | 'connecting' | 'connected' | 'reconnecting';

export interface TypingEvent {
  conversationId: string;
  isTyping: boolean;
}

/**
 * Single SignalR connection to /hubs/chat for the whole app.
 * Connects automatically after login and disconnects on logout.
 * Pages subscribe to the event streams they need.
 */
@Injectable({ providedIn: 'root' })
export class RealtimeService {
  private readonly auth = inject(AuthService);
  private connection: signalR.HubConnection | null = null;

  readonly state = signal<ConnectionState>('disconnected');

  /** Conversations where the AI is currently generating a reply (survives page navigation). */
  readonly typingConversations = signal<ReadonlySet<string>>(new Set());

  readonly messageCreated$ = new Subject<Message>();
  readonly conversationUpdated$ = new Subject<ConversationSummary>();
  readonly aiTyping$ = new Subject<TypingEvent>();
  /** Fires after a reconnect so pages can reload data they may have missed. */
  readonly reconnected$ = new Subject<void>();

  constructor() {
    effect(() => {
      if (this.auth.isLoggedIn()) void this.start();
      else void this.stop();
    });
  }

  private async start(): Promise<void> {
    if (this.connection) return;

    const connection = new signalR.HubConnectionBuilder()
      .withUrl(`${environment.apiUrl}/hubs/chat`, { accessTokenFactory: () => this.auth.token() ?? '' })
      .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
      .configureLogging(signalR.LogLevel.Warning)
      .build();

    connection.on('MessageCreated', (m: Message) => {
      if (m.senderType === 'Ai' || m.senderType === 'System') this.setTyping(m.conversationId, false);
      this.messageCreated$.next(m);
    });
    connection.on('ConversationUpdated', (c: ConversationSummary) => this.conversationUpdated$.next(c));
    connection.on('AiTyping', (e: TypingEvent) => {
      this.setTyping(e.conversationId, e.isTyping);
      this.aiTyping$.next(e);
    });

    connection.onreconnecting(() => this.state.set('reconnecting'));
    connection.onreconnected(() => {
      this.state.set('connected');
      this.reconnected$.next();
    });
    connection.onclose(() => {
      // Automatic reconnect gave up (or the server went down): start a fresh connection later.
      this.state.set('disconnected');
      if (this.connection === connection) {
        this.connection = null;
        setTimeout(() => this.auth.isLoggedIn() && void this.start(), 5000);
      }
    });

    this.connection = connection;
    this.state.set('connecting');
    try {
      await connection.start();
      this.state.set('connected');
    } catch (err) {
      console.warn('SignalR connection failed', err);
      this.state.set('disconnected');
      this.connection = null;
      setTimeout(() => this.auth.isLoggedIn() && void this.start(), 5000);
    }
  }

  isTyping(conversationId: string | null): boolean {
    return !!conversationId && this.typingConversations().has(conversationId);
  }

  private setTyping(conversationId: string, isTyping: boolean): void {
    this.typingConversations.update(set => {
      if (set.has(conversationId) === isTyping) return set;
      const next = new Set(set);
      if (isTyping) next.add(conversationId); else next.delete(conversationId);
      return next;
    });
  }

  private async stop(): Promise<void> {
    const connection = this.connection;
    this.connection = null;
    if (connection) await connection.stop();
    this.state.set('disconnected');
    this.typingConversations.set(new Set());
  }
}
