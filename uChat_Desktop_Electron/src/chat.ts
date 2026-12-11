import type { Account, Message, Room } from './protocol';
import { button, el, errorText, form, notify } from './view';

type Entry = Message & { state?: 'pending' | 'failed' };
const api = window.uchat;
function timestamp(value: string) {
  const date = new Date(value);
  const pad = (v: number) => String(v).padStart(2, '0');
  return (
    date.getFullYear() +
    '-' +
    pad(date.getMonth() + 1) +
    '-' +
    pad(date.getDate()) +
    ' ' +
    pad(date.getHours()) +
    ':' +
    pad(date.getMinutes())
  );
}
export class Conversation {
  private room?: Room;
  private account?: Account;
  private messages = new Map<string, Entry>();
  private editing?: string;
  private target?: string;
  private recent: number[] = [];
  private loaded = false;
  private readonly draft = el<HTMLTextAreaElement>('draft');
  private readonly list = el('messages');
  constructor() {
    form('composer').onsubmit = (event) => {
      event.preventDefault();
      void this.send();
    };
    this.draft.oninput = () => this.validate();
    this.draft.onkeydown = (event) => {
      if (event.key === 'Enter' && !event.shiftKey && !event.isComposing) {
        event.preventDefault();
        void this.send();
      }
    };
    button('cancelEdit').onclick = () => this.resetDraft();
    this.list.oncontextmenu = (event) => {
      const row = (event.target as Element).closest<HTMLElement>(
        '[data-message]',
      );
      if (!row) return;
      event.preventDefault();
      const msg = this.messages.get(row.dataset.message || '');
      if (!msg || !this.room) return;
      const owner = this.room.chatMemberId;
      this.target = msg.MessageId;
      const menu = el('actions');
      menu
        .querySelectorAll<HTMLElement>(
          '[data-action="delete"],[data-action="edit"]',
        )
        .forEach(
          (item) => (item.hidden = msg.SenderId !== owner || !!msg.state),
        );
      menu.hidden = false;
      menu.style.left =
        Math.min(event.clientX, window.innerWidth - menu.offsetWidth) + 'px';
      menu.style.top =
        Math.min(event.clientY, window.innerHeight - menu.offsetHeight) + 'px';
    };
    document.addEventListener('pointerdown', (event) => {
      if (!el('actions').contains(event.target as Node))
        el('actions').hidden = true;
    });
    document.addEventListener('keydown', (event) => {
      if (event.key === 'Escape') el('actions').hidden = true;
    });
    el('actions').onclick = (event) => {
      const action = (event.target as HTMLElement).dataset.action;
      if (action)
        void this.act(action).catch((error) => notify(errorText(error)));
    };
  }
  private validate() {
    const length = this.draft.value.length;
    this.draft.classList.toggle('warn', length >= 950 && length < 1000);
    this.draft.classList.toggle('invalid', length >= 1000);
    button('send').disabled = length >= 1000;
  }
  private resetDraft() {
    this.editing = undefined;
    this.draft.value = '';
    el('editHint').hidden = true;
    this.validate();
  }
  clear() {
    this.room = undefined;
    this.account = undefined;
    this.loaded = false;
    this.messages.clear();
    this.list.replaceChildren();
    this.recent = [];
    this.resetDraft();
    el('actions').hidden = true;
  }
  select(room: Room, account: Account) {
    if (this.room?.chatId === room.chatId) return;
    this.clear();
    this.room = room;
    this.account = account;
    el('roomName').textContent = room.chatName;
    el('directory').hidden = true;
    el('chat').hidden = false;
    this.draft.focus();
  }
  reconnect() {
    this.loaded = false;
  }
  async poll() {
    const room = this.room;
    if (!room) return;
    const base = { ChatId: room.chatId, ChatMemberId: room.chatMemberId };
    const results = this.loaded
      ? [
          await api.request({ ...base, RequestType: 'get_new' }),
          await api.request({ ...base, RequestType: 'get_update' }),
        ]
      : [await api.request({ ...base, RequestType: 'open_chat' })];
    if (room !== this.room) return;
    let changed = !this.loaded;
    if (!this.loaded) {
      const ids = new Set(results[0].Data?.map((msg) => msg.MessageId));
      for (const [id, msg] of this.messages)
        if (!msg.state && !ids.has(id)) this.messages.delete(id);
    }
    for (const result of results)
      for (const msg of result.Data || []) {
        if (msg.ChatId !== room.chatId) continue;
        if (msg.DataType === 2) {
          if (this.messages.delete(msg.MessageId)) changed = true;
          if (this.editing === msg.MessageId) this.resetDraft();
        } else if (msg.TextContent?.trim()) {
          const old = this.messages.get(msg.MessageId);
          if (
            !old ||
            old.state ||
            old.TextContent !== msg.TextContent ||
            old.DataType !== msg.DataType
          ) {
            this.messages.set(msg.MessageId, msg);
            changed = true;
          }
        }
      }
    if (changed) this.render(!this.loaded);
    this.loaded = true;
  }
  private render(forceBottom = false) {
    const nearBottom =
      this.list.scrollHeight - this.list.clientHeight - this.list.scrollTop <
      35;
    const nodes = document.createDocumentFragment();
    let previous: Entry | undefined;
    for (const msg of [...this.messages.values()].sort(
      (a, b) => Date.parse(a.CreateDateTime) - Date.parse(b.CreateDateTime),
    )) {
      const row = document.createElement('article');
      const time = timestamp(msg.CreateDateTime);
      const grouped =
        previous?.SenderId === msg.SenderId &&
        timestamp(previous.CreateDateTime) === time;
      row.className =
        'message' + (grouped ? ' continued' : '') + ' ' + (msg.state || '');
      row.dataset.message = msg.MessageId;
      if (!grouped) {
        const header = document.createElement('header'),
          stamp = document.createElement('time');
        header.textContent = msg.SenderName;
        stamp.textContent = time;
        header.append(stamp);
        row.append(header);
      }
      const body = document.createElement('div');
      body.textContent = msg.TextContent;
      row.append(body);
      nodes.append(row);
      previous = msg;
    }
    this.list.replaceChildren(nodes);
    if (forceBottom || nearBottom) this.list.scrollTop = this.list.scrollHeight;
  }
  private async act(action: string) {
    const msg = this.messages.get(this.target || '');
    const room = this.room;
    el('actions').hidden = true;
    if (!msg || !room) return;
    if (action === 'copy' || action === 'id') {
      await api.copy(action === 'copy' ? msg.TextContent : msg.MessageId);
      return;
    }
    if (msg.SenderId !== room.chatMemberId) return;
    if (action === 'edit') {
      this.editing = msg.MessageId;
      el('editHint').hidden = false;
      this.draft.value = msg.TextContent;
      this.validate();
      this.draft.focus();
      return;
    }
    if (action === 'delete') {
      await api.request({
        RequestType: 'del_message',
        ChatId: room.chatId,
        ChatMemberId: room.chatMemberId,
        MessageId: msg.MessageId,
      });
      if (room !== this.room) return;
      this.messages.delete(msg.MessageId);
      if (this.editing === msg.MessageId) this.resetDraft();
      this.render();
    }
  }
  private async send() {
    const room = this.room,
      text = this.draft.value.trim(),
      editing = this.editing;
    if (!room || !this.account || !text || this.draft.value.length >= 1000)
      return;
    if (!editing) {
      this.recent = this.recent.filter((t) => t > Date.now() - 2000);
      if (this.recent.length >= 5) {
        notify("You're sending too fast! Take a rest!");
        return;
      }
      this.recent.push(Date.now());
    }
    const id = editing || crypto.randomUUID();
    const previous = this.messages.get(id);
    const entry: Entry = {
      MessageId: id,
      ChatId: room.chatId,
      SenderId: room.chatMemberId,
      SenderName: this.account.username,
      CreateDateTime: previous?.CreateDateTime || new Date().toISOString(),
      TextContent: text,
      DataType: editing ? 1 : 0,
      state: 'pending',
    };
    this.messages.set(id, entry);
    this.resetDraft();
    this.render(true);
    this.draft.focus();
    try {
      await api.request({
        RequestType: editing ? 'edit_message' : 'send_message',
        ChatId: room.chatId,
        ChatMemberId: room.chatMemberId,
        MessageId: id,
        MessageContext: text,
      });
      delete entry.state;
    } catch (error) {
      entry.state = 'failed';
      if (room === this.room) {
        notify(errorText(error));
        if (previous) this.messages.set(id, previous);
        if (!this.draft.value && editing) {
          this.editing = editing;
          this.draft.value = text;
          el('editHint').hidden = false;
          this.validate();
        }
      }
    }
    if (room === this.room) this.render();
  }
}
