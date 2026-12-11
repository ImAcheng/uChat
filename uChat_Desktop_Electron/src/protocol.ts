export interface Account {
  accountId: string;
  username: string;
}
export interface Room {
  chatId: string;
  chatMemberId: string;
  chatName: string;
}
export interface RoomUpdate {
  ChatId: string;
  ChatMemberId: string;
  ChatName: string;
}
export interface Message {
  MessageId: string;
  ChatId: string;
  SenderId: string;
  SenderName: string;
  TextContent: string;
  CreateDateTime: string;
  DataType: number;
}
export type Operation =
  | 'get_chat_update'
  | 'open_chat'
  | 'get_new'
  | 'get_update'
  | 'edit_message'
  | 'send_message'
  | 'del_message';
export interface ChatRequest {
  RequestType: Operation;
  ChatId?: string;
  ChatMemberId?: string;
  MessageId?: string;
  MessageContext?: string;
}
export interface Answer {
  Success: boolean;
  Message?: string;
  Data?: Message[];
  ChatData?: RoomUpdate[];
}
export type WindowMode = 'connect' | 'login' | 'register' | 'main';
export interface Desktop {
  server(): Promise<string>;
  connect(address: string): Promise<void>;
  resume(): Promise<Account | null>;
  login(username: string, password: string): Promise<Account>;
  register(
    username: string,
    password: string,
    nickname: string,
    genderCode: number,
  ): Promise<void>;
  logout(): Promise<void>;
  search(keyword: string): Promise<Account[]>;
  rooms(): Promise<Room[]>;
  open(target: string): Promise<Room>;
  request(data: ChatRequest): Promise<Answer>;
  heartbeat(): Promise<void>;
  layout(mode: WindowMode): Promise<void>;
  control(action: 'close' | 'minimize' | 'maximize'): Promise<void>;
  copy(value: string): Promise<void>;
}
declare global {
  interface Window {
    uchat: Desktop;
  }
}
export function serverOrigin(value: string) {
  const input = value.trim().replace(/^\.:(\d+)$/, 'localhost:$1');
  if (!input || input === '.') throw new Error('Invalid server address');
  const url = new URL(input.includes('://') ? input : 'http://' + input);
  if (
    !['https:', 'http:'].includes(url.protocol) ||
    url.username ||
    url.password ||
    url.pathname !== '/' ||
    url.search ||
    url.hash
  )
    throw new Error('Invalid server address');
  return url.origin;
}
