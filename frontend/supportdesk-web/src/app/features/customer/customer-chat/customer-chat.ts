import { Component, DestroyRef, OnInit, computed, inject, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ConversationDetails, ConversationSummary, Message } from '../../../core/models';
import { ConversationApiService } from '../../../core/services/conversation-api.service';
import { RealtimeService } from '../../../core/services/realtime.service';
import { AuthService } from '../../../core/services/auth.service';
import { ToastService } from '../../../core/services/toast.service';
import { MessageThread } from '../../../shared/components/message-thread';
import { Composer } from '../../../shared/components/composer';
import { StatusBadge } from '../../../shared/components/status-badge';
import { TimeAgoPipe } from '../../../shared/pipes/pipes';
import { upsertById, upsertConversation } from '../../../shared/list-utils';

/** Customer page: my conversations (left) + live chat (right). Route: /chat and /chat/:id */
@Component({
  selector: 'app-customer-chat',
  imports: [RouterLink, MessageThread, Composer, StatusBadge, TimeAgoPipe],
  templateUrl: './customer-chat.html',
  styleUrl: './customer-chat.scss',
})
export class CustomerChat implements OnInit {
  private readonly api = inject(ConversationApiService);
  private readonly realtime = inject(RealtimeService);
  private readonly toast = inject(ToastService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly auth = inject(AuthService);

  protected readonly conversations = signal<ConversationSummary[]>([]);
  protected readonly loadingList = signal(true);
  protected readonly selectedId = signal<string | null>(null);
  /** /chat/new -> composing the first message of a new conversation. */
  protected readonly isNewMode = signal(false);
  protected readonly details = signal<ConversationDetails | null>(null);
  protected readonly loadingChat = signal(false);
  protected readonly sending = signal(false);
  protected readonly switching = signal(false);

  protected readonly conversation = computed(() => this.details()?.conversation ?? null);
  protected readonly messages = computed(() => this.details()?.messages ?? []);
  protected readonly isTyping = computed(() => this.realtime.isTyping(this.selectedId()));
  protected readonly isEnded = computed(() => this.conversation()?.status === 'Ended');
  /** "Talk to a human" is shown only while the AI is answering. Going back to the AI is the admin's decision. */
  protected readonly withAi = computed(() => this.conversation()?.status === 'AiActive');
  protected readonly firstName = computed(() => this.auth.user()?.fullName.split(' ')[0] ?? '');

  private readonly composer = viewChild(Composer);

  protected readonly suggestions = [
    'My printer is not printing invoices',
    'I can’t log in to the ERP',
    'How do I create a sales invoice?',
    'الطابعة مش بتطبع الفواتير',
  ];

  ngOnInit(): void {
    this.loadConversations();

    this.route.paramMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(params => {
      const raw = params.get('id');
      const id = raw === 'new' ? null : raw;
      this.isNewMode.set(raw === 'new');
      this.selectedId.set(id);
      this.details.set(null);
      if (id) this.loadConversation(id);
    });

    this.listenToRealtime();
  }

  // ───────── data loading

  private loadConversations(): void {
    this.api.getMine().subscribe({
      next: list => {
        this.conversations.set(list);
        this.loadingList.set(false);
      },
      error: () => this.loadingList.set(false),
    });
  }

  private loadConversation(id: string): void {
    this.loadingChat.set(true);
    this.api.getById(id).subscribe({
      next: d => {
        if (this.selectedId() === id) this.details.set(d);
        this.loadingChat.set(false);
      },
      error: () => {
        this.loadingChat.set(false);
        this.router.navigate(['/chat']);
      },
    });
  }

  // ───────── real-time events (SignalR)

  private listenToRealtime(): void {
    this.realtime.messageCreated$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((m: Message) => {
      if (m.conversationId === this.selectedId()) this.appendMessage(m);
    });

    this.realtime.conversationUpdated$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((c: ConversationSummary) => {
      this.conversations.update(list => upsertConversation(list, c));
      this.details.update(d => (d && d.conversation.id === c.id ? { ...d, conversation: c } : d));
    });


    // After a reconnect we may have missed events -> reload.
    this.realtime.reconnected$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => {
      this.loadConversations();
      const id = this.selectedId();
      if (id) this.loadConversation(id);
    });
  }

  private appendMessage(m: Message): void {
    this.details.update(d => (d ? { ...d, messages: upsertById(d.messages, m) } : d));
  }


  // ───────── actions

  protected send(text: string): void {
    const id = this.selectedId();
    this.sending.set(true);

    if (!id) {
      // First message of a new conversation -> create it.
      this.api.create(text).subscribe({
        next: d => {
          this.sending.set(false);
          this.conversations.update(list => upsertConversation(list, d.conversation));
          this.router.navigate(['/chat', d.conversation.id]);
        },
        error: () => this.sending.set(false),
      });
      return;
    }

    this.api.sendMessage(id, text).subscribe({
      next: m => {
        this.sending.set(false);
        this.appendMessage(m);
      },
      error: () => this.sending.set(false),
    });
  }

  protected useSuggestion(text: string): void {
    this.send(text);
  }

  protected endConversation(): void {
    const id = this.selectedId();
    if (!id || !confirm('End this conversation? You can always start a new one.')) return;
    this.api.end(id).subscribe(() => this.toast.success('Conversation ended.'));
  }

  protected talkToHuman(): void {
    const id = this.selectedId();
    if (!id || this.switching()) return;
    this.switching.set(true);
    this.api.requestHuman(id).subscribe({
      next: summary => {
        this.details.update(d => (d && d.conversation.id === summary.id ? { ...d, conversation: summary } : d));
        this.conversations.update(list => upsertConversation(list, summary));
        this.switching.set(false);
        this.toast.success('A support specialist will join the conversation shortly.');
      },
      error: () => this.switching.set(false),
    });
  }

  protected newConversation(): void {
    this.router.navigate(['/chat', 'new']).then(() => this.composer()?.focus());
  }
}
