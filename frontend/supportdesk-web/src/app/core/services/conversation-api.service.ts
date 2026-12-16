import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { environment } from '../../../environments/environment';
import {
  ConversationDetails,
  ConversationStatus,
  ConversationSummary,
  Message,
  PagedResult,
  StatusCounts,
} from '../models';

/** Customer endpoints: /api/conversations */
@Injectable({ providedIn: 'root' })
export class ConversationApiService {
  private readonly http = inject(HttpClient);
  private readonly url = `${environment.apiUrl}/api/conversations`;

  getMine() {
    return this.http.get<ConversationSummary[]>(this.url);
  }

  getById(id: string) {
    return this.http.get<ConversationDetails>(`${this.url}/${id}`);
  }

  create(initialMessage: string, title?: string) {
    return this.http.post<ConversationDetails>(this.url, { initialMessage, title });
  }

  sendMessage(id: string, content: string) {
    return this.http.post<Message>(`${this.url}/${id}/messages`, { content });
  }

  end(id: string) {
    return this.http.post<ConversationSummary>(`${this.url}/${id}/end`, {});
  }

  /** Talk to a support agent: the AI stops replying (status -> NeedsReply). Only an admin can return it to the AI. */
  requestHuman(id: string) {
    return this.http.post<ConversationSummary>(`${this.url}/${id}/request-human`, {});
  }
}

/** Admin endpoints: /api/admin/conversations */
@Injectable({ providedIn: 'root' })
export class AdminApiService {
  private readonly http = inject(HttpClient);
  private readonly url = `${environment.apiUrl}/api/admin/conversations`;

  search(status: ConversationStatus | null, search: string, page = 1, pageSize = 30) {
    let params = new HttpParams().set('page', page).set('pageSize', pageSize);
    if (status) params = params.set('status', status);
    if (search.trim()) params = params.set('search', search.trim());
    return this.http.get<PagedResult<ConversationSummary>>(this.url, { params });
  }

  stats() {
    return this.http.get<StatusCounts>(`${this.url}/stats`);
  }

  getById(id: string) {
    return this.http.get<ConversationDetails>(`${this.url}/${id}`);
  }

  takeOver(id: string) {
    return this.http.post<ConversationSummary>(`${this.url}/${id}/take-over`, {});
  }

  reply(id: string, content: string) {
    return this.http.post<Message>(`${this.url}/${id}/messages`, { content });
  }

  returnToAi(id: string) {
    return this.http.post<ConversationSummary>(`${this.url}/${id}/return-to-ai`, {});
  }

  close(id: string) {
    return this.http.post<ConversationSummary>(`${this.url}/${id}/close`, {});
  }
}
