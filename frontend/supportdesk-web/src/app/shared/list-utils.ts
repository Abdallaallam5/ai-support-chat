import { ConversationSummary } from '../core/models';

/** Insert or replace an item by id (keeps the original order, appends new items at the end). */
export function upsertById<T extends { id: string }>(list: T[], item: T): T[] {
  const index = list.findIndex(x => x.id === item.id);
  if (index === -1) return [...list, item];
  const copy = [...list];
  copy[index] = item;
  return copy;
}

/** Insert or replace a conversation and keep the list sorted by latest activity. */
export function upsertConversation(list: ConversationSummary[], item: ConversationSummary): ConversationSummary[] {
  return upsertById(list, item).sort(
    (a, b) => new Date(b.lastMessageAt).getTime() - new Date(a.lastMessageAt).getTime(),
  );
}
