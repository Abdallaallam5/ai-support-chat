import { Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Subject, debounceTime } from 'rxjs';
import {
  ConversationDetails,
  ConversationStatus,
  ConversationSummary,
  Message,
  STATUS_LABELS,
  StatusCounts,
} from '../../../core/models';
import { AdminApiService } from '../../../core/services/conversation-api.service';
import { AuthService } from '../../../core/services/auth.service';
import { RealtimeService } from '../../../core/services/realtime.service';
import { ToastService } from '../../../core/services/toast.service';
import { MessageThread } from '../../../shared/components/message-thread';
import { Composer } from '../../../shared/components/composer';
import { StatusBadge } from '../../../shared/components/status-badge';
import { InitialsPipe, TimeAgoPipe } from '../../../shared/pipes/pipes';
import { upsertById, upsertConversation } from '../../../shared/list-utils';

interface StatusTab {
  status: ConversationStatus | null;
  label: string;
  hint: string;
}

/** Admin dashboard: status counters, filterable list, conversation panel with actions. Route: /admin and /admin/:id */
@Component({
  selector: 'app-admin-dashboard',
  imports: [RouterLink, MessageThread, Composer, StatusBadge, TimeAgoPipe, InitialsPipe],
  templateUrl: './admin-dashboard.html',
  styleUrl: './admin-dashboard.scss',
})
export class AdminDashboard implements OnInit {
  private readonly api = inject(AdminApiService);
  private readonly auth = inject(AuthService);
  private readonly realtime = inject(RealtimeService);
  private readonly toast = inject(ToastService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  private static readonly PAGE_SIZE = 30;

  protected readonly tabs: StatusTab[] = [
    { status: null, label: 'All', hint: 'All conversations' },
    { status: 'NeedsReply', label: STATUS_LABELS.NeedsReply, hint: 'Waiting for a human' },
    { status: 'AiActive', label: STATUS_LABELS.AiActive, hint: 'Handled by the assistant' },
    { status: 'HumanActive', label: STATUS_LABELS.HumanActive, hint: 'Handled by an admin' },
    { status: 'Ended', label: STATUS_LABELS.Ended, hint: 'Closed' },
  ];

  // ───────── list state
  protected readonly filter = signal<ConversationStatus | null>(null);
  protected readonly search = signal('');
  protected readonly items = signal<ConversationSummary[]>([]);
  protected readonly total = signal(0);
  protected readonly page = signal(1);
  protected readonly loadingList = signal(true);
  protected readonly stats = signal<StatusCounts | null>(null);
  protected readonly hasMore = computed(() => this.items().length < this.total());

  // ───────── selected conversation state
  protected readonly selectedId = signal<string | null>(null);
  protected readonly details = signal<ConversationDetails | null>(null);
  protected readonly loadingChat = signal(false);
  protected readonly busyAction = signal<string | null>(null);

  protected readonly conversation = computed(() => this.details()?.conversation ?? null);
  protected readonly messages = computed(() => this.details()?.messages ?? []);
  protected readonly isTyping = computed(() => this.realtime.isTyping(this.selectedId()));

  /** Rules shown in the UI mirror the backend state machine. */
  protected readonly isMine = computed(() => {
    const c = this.conversation();
    return c?.status === 'HumanActive' && c.assignedAdminId === this.auth.user()?.id;
  });
  protected readonly handledByOther = computed(() => {
    const c = this.conversation();
    return c?.status === 'HumanActive' && c.assignedAdminId !== this.auth.user()?.id;
  });
  protected readonly canTakeOver = computed(() => {
    const s = this.conversation()?.status;
    return s === 'AiActive' || s === 'NeedsReply';
  });

  private readonly searchInput$ = new Subject<string>();
  private readonly refreshStats$ = new Subject<void>();

  ngOnInit(): void {
    this.loadList(true);
    this.loadStats();

    this.searchInput$.pipe(debounceTime(300), takeUntilDestroyed(this.destroyRef)).subscribe(value => {
      this.search.set(value);
      this.loadList(true);
    });
    this.refreshStats$.pipe(debounceTime(400), takeUntilDestroyed(this.destroyRef)).subscribe(() => this.loadStats());

    this.route.paramMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(params => {
      const id = params.get('id');
      this.selectedId.set(id);
      this.details.set(null);
      if (id) this.loadConversation(id);
    });

    this.listenToRealtime();
  }

  // ───────── data loading

  protected loadList(reset: boolean): void {
    const page = reset ? 1 : this.page() + 1;
    this.loadingList.set(true);
    this.api.search(this.filter(), this.search(), page, AdminDashboard.PAGE_SIZE).subscribe({
      next: result => {
        this.items.update(list => (reset ? result.items : [...list, ...result.items]));
        this.total.set(result.totalCount);
        this.page.set(page);
        this.loadingList.set(false);
      },
      error: () => this.loadingList.set(false),
    });
  }

  private loadStats(): void {
    this.api.stats().subscribe(s => this.stats.set(s));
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
        this.router.navigate(['/admin']);
      },
    });
  }

  protected count(status: ConversationStatus | null): number {
    const s = this.stats();
    if (!s) return 0;
    switch (status) {
      case 'AiActive': return s.aiActive;
      case 'NeedsReply': return s.needsReply;
      case 'HumanActive': return s.humanActive;
      case 'Ended': return s.ended;
      default: return s.aiActive + s.needsReply + s.humanActive + s.ended;
    }
  }

  protected setFilter(status: ConversationStatus | null): void {
    if (this.filter() === status) return;
    this.filter.set(status);
    this.loadList(true);
  }

  protected onSearch(value: string): void {
    this.searchInput$.next(value);
  }

  // ───────── real-time events

  private listenToRealtime(): void {
    this.realtime.messageCreated$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((m: Message) => {
      if (m.conversationId === this.selectedId()) {
        this.details.update(d => (d ? { ...d, messages: upsertById(d.messages, m) } : d));
      }
    });

    this.realtime.conversationUpdated$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((c: ConversationSummary) => {
      const previous = this.items().find(x => x.id === c.id);
      if (c.status === 'NeedsReply' && previous?.status !== 'NeedsReply') {
        this.toast.info(`“${c.customerName ?? 'A customer'}” needs a reply.`);
      }

      this.items.update(list =>
        this.matchesCurrentView(c, !!previous) ? upsertConversation(list, c) : list.filter(x => x.id !== c.id),
      );
      this.details.update(d => (d && d.conversation.id === c.id ? { ...d, conversation: c } : d));
      this.refreshStats$.next();
    });


    this.realtime.reconnected$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => {
      this.loadList(true);
      this.loadStats();
      const id = this.selectedId();
      if (id) this.loadConversation(id);
    });
  }

  private matchesCurrentView(c: ConversationSummary, alreadyListed: boolean): boolean {
    const filter = this.filter();
    if (filter && c.status !== filter) return false;
    const q = this.search().trim().toLowerCase();
    if (!q || alreadyListed) return true;
    return [c.title, c.customerName, c.lastMessagePreview].some(v => v?.toLowerCase().includes(q));
  }


  // ───────── admin actions

  protected takeOver(): void {
    this.run('take-over', id => this.api.takeOver(id), 'You are now handling this conversation.');
  }

  protected returnToAi(): void {
    this.run('return', id => this.api.returnToAi(id), 'Conversation returned to the AI assistant.');
  }

  protected close(): void {
    if (!confirm('Close this conversation? The customer will not be able to send more messages.')) return;
    this.run('close', id => this.api.close(id), 'Conversation closed.');
  }

  protected reply(text: string): void {
    const id = this.selectedId();
    if (!id) return;
    this.busyAction.set('reply');
    this.api.reply(id, text).subscribe({
      next: m => {
        this.details.update(d => (d ? { ...d, messages: upsertById(d.messages, m) } : d));
        this.busyAction.set(null);
      },
      error: () => this.busyAction.set(null),
    });
  }

  private run(
    name: string,
    call: (id: string) => ReturnType<AdminApiService['takeOver']>,
    successText: string,
  ): void {
    const id = this.selectedId();
    if (!id) return;
    this.busyAction.set(name);
    call(id).subscribe({
      next: summary => {
        this.details.update(d => (d ? { ...d, conversation: summary } : d));
        this.busyAction.set(null);
        this.toast.success(successText);
      },
      error: () => {
        this.busyAction.set(null);
        this.loadConversation(id); // state probably changed (e.g. another admin took it) -> refresh
      },
    });
  }
}
