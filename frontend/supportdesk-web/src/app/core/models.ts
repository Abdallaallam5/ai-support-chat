// Types mirror the API DTOs (SupportDesk.Application/DTOs).

export type UserRole = 'Customer' | 'Admin';
export type ConversationStatus = 'AiActive' | 'NeedsReply' | 'HumanActive' | 'Ended';
export type SenderType = 'Customer' | 'Ai' | 'Admin' | 'System';

export interface User {
  id: string;
  fullName: string;
  email: string;
  role: UserRole;
}

export interface AuthResponse {
  accessToken: string;
  expiresAt: string;
  user: User;
}

export interface LoginRequest {
  email: string;
  password: string;
}

export interface RegisterRequest {
  fullName: string;
  email: string;
  password: string;
}

export interface Message {
  id: string;
  conversationId: string;
  senderType: SenderType;
  senderUserId: string | null;
  senderName: string | null;
  content: string;
  createdAt: string;
}

export interface ConversationSummary {
  id: string;
  title: string;
  status: ConversationStatus;
  customerId: string;
  customerName: string | null;
  assignedAdminId: string | null;
  assignedAdminName: string | null;
  lastMessagePreview: string | null;
  createdAt: string;
  lastMessageAt: string;
  endedAt: string | null;
}

export interface ConversationDetails {
  conversation: ConversationSummary;
  messages: Message[];
}

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export interface StatusCounts {
  aiActive: number;
  needsReply: number;
  humanActive: number;
  ended: number;
}

/** RFC 7807 error body returned by the API. */
export interface ProblemDetails {
  title?: string;
  detail?: string;
  status?: number;
  errors?: Record<string, string[]>;
}

export const STATUS_LABELS: Record<ConversationStatus, string> = {
  AiActive: 'AI Active',
  NeedsReply: 'Needs Reply',
  HumanActive: 'Human Active',
  Ended: 'Ended',
};
