import { app, safeStorage } from 'electron';
import { createHash, randomUUID } from 'node:crypto';
import fs from 'node:fs/promises';
import path from 'node:path';
import { Channel } from './socket';
import {
  serverOrigin,
  type Account,
  type Answer,
  type ChatRequest,
  type Room,
} from './protocol';

const hash = (text: string) =>
  createHash('sha256').update(text.trim()).digest('hex');
const config = (name: string) => path.join(app.getPath('userData'), name);
const legacy = (name: string) =>
  path.join(process.env.LOCALAPPDATA || app.getPath('appData'), '.uChat', name);
async function read(file: string) {
  try {
    return (await fs.readFile(file, 'utf8')).trim();
  } catch (error) {
    if ((error as NodeJS.ErrnoException).code === 'ENOENT') return '';
    throw error;
  }
}
async function save(name: string, value: string) {
  const file = config(name);
  await fs.mkdir(path.dirname(file), { recursive: true });
  const temp = file + '.' + randomUUID() + '.tmp';
  try {
    await fs.writeFile(temp, value, { mode: 0o600 });
    await fs.rename(temp, file);
  } finally {
    await fs.rm(temp, { force: true });
  }
}
export class Service {
  private origin = '';
  private account?: Account;
  private presence?: Channel;
  private chat?: Channel;
  async server() {
    return (
      (await read(config('server.txt'))) ||
      (await read(legacy('Config/Servers.ucprop')))
    );
  }
  close() {
    this.presence?.close();
    this.chat?.close();
  }
  async connect(address: string) {
    const origin = serverOrigin(address);
    const ws = origin.replace(/^http/, 'ws') + '/api/ws/';
    const presence = await Channel.open(ws + 'account');
    let chat: Channel | undefined;
    try {
      chat = await Channel.open(ws + 'chat');
      await save('server.txt', address.trim());
    } catch (error) {
      presence.close();
      chat?.close();
      throw error;
    }
    this.close();
    if (this.origin !== origin) this.account = undefined;
    this.origin = origin;
    this.presence = presence;
    this.chat = chat;
  }
  private async http<T>(route: string, body?: object): Promise<T> {
    const result = await fetch(this.origin + '/api/' + route, {
      method: body ? 'POST' : 'GET',
      redirect: 'error',
      signal: AbortSignal.timeout(15000),
      headers: body ? { 'Content-Type': 'application/json' } : {},
      body: body && JSON.stringify(body),
    });
    const data = await result.json();
    if (!result.ok || data.success === false)
      throw Error(data.message || 'HTTP ' + result.status);
    return data as T;
  }
  async resume() {
    // Only reuse a saved login at the server it came from.
    let saved: { accountId: string; password: string } | undefined;
    const file = await read(config('login.json'));
    if (file) {
      const entry = JSON.parse(file);
      if (entry.origin === this.origin && entry.secret)
        saved = JSON.parse(
          safeStorage.decryptString(Buffer.from(entry.secret, 'base64')),
        );
    } else {
      const previous = await read(legacy('Config/Servers.ucprop'));
      if (previous && serverOrigin(previous) === this.origin) {
        const yaml = await read(legacy('SavedLogin.yml'));
        const accountId = /^accountId:\s*([\da-f-]{36})\s*$/im.exec(yaml)?.[1];
        const password = /^password:\s*([a-f\d]{64})\s*$/im.exec(yaml)?.[1];
        if (accountId && password) saved = { accountId, password };
      }
    }
    if (!saved) return null;
    const { account } = await this.http<{ account: Account }>(
      'account/d-login',
      saved,
    );
    this.account = account;
    return account;
  }
  async login(username: string, raw: string) {
    const password = hash(raw);
    const { account } = await this.http<{ account: Account }>('account/login', {
      username,
      password,
    });
    const secret = safeStorage.isEncryptionAvailable()
      ? safeStorage
          .encryptString(
            JSON.stringify({ accountId: account.accountId, password }),
          )
          .toString('base64')
      : null;
    await save('login.json', JSON.stringify({ origin: this.origin, secret }));
    this.account = account;
    return account;
  }
  async register(
    username: string,
    raw: string,
    nickname: string,
    genderCode: number,
  ) {
    await this.http('account/create', {
      username,
      password: hash(raw),
      nickname: nickname || null,
      genderCode,
    });
  }
  async logout() {
    await save('login.json', '{}');
    this.account = undefined;
  }
  private get user() {
    if (!this.account) throw Error('Please login to use uChat.');
    return this.account;
  }
  search(keyword: string) {
    return this.http<Account[]>(
      'account/find/' +
        encodeURIComponent(keyword) +
        '/' +
        encodeURIComponent(this.user.username),
    );
  }
  async rooms() {
    return (
      await this.http<{ chat: Room[] }>('chat/get-chats/' + this.user.accountId)
    ).chat;
  }
  async open(target: string) {
    return (
      await this.http<{ chat: Room }>('chat/open-by-user', {
        requester: this.user.accountId,
        target,
      })
    ).chat;
  }
  request(data: ChatRequest) {
    if (!this.chat) throw Error('Disconnected');
    return this.chat.request<Answer>({
      ...data,
      AccountId: this.user.accountId,
    });
  }
  async heartbeat() {
    if (this.account && this.presence)
      await this.presence.request({
        AccountId: this.user.accountId,
        RequestType: 'online_update',
        RequestTime: new Date().toISOString(),
      });
  }
}
