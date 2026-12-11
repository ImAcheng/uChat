import './index.css';
import { Conversation } from './chat';
import {
  serverOrigin,
  type Account,
  type Room,
  type WindowMode,
} from './protocol';
import {
  actionButton,
  button,
  el,
  errorText,
  form,
  input,
  lang,
  notify,
} from './view';

const api = window.uchat;
const conversation = new Conversation();
const rooms = new Map<string, Room>();
let account: Account | undefined,
  session = 0,
  directoryVersion = 0,
  mode: WindowMode,
  server: string;
let polling: ReturnType<typeof setTimeout>;
let activeRoom: string | undefined;
const fields = (id: string) =>
  Object.fromEntries(new FormData(form(id))) as Record<string, string>;
function show(next: WindowMode) {
  mode = next;
  for (const name of ['connect', 'login', 'register', 'main'])
    el(name).hidden = name !== next;
  el('titlebar').hidden = next === 'connect';
  button('min').hidden = button('max').hidden = next !== 'main';
  void api.layout(next);
}
function directory() {
  directoryVersion++;
  conversation.clear();
  activeRoom = undefined;
  el('directory').hidden = false;
  el('chat').hidden = true;
  input('keyword').value = '';
  el('results').replaceChildren();
}
function openRoom(room: Room) {
  if (!account) return;
  directoryVersion++;
  activeRoom = room.chatId;
  conversation.select(room, account);
}
function updateRoom(room: Room, first = false) {
  const old = rooms.get(room.chatId);
  const list = el('rooms');
  let row = Array.from(list.querySelectorAll('button')).find(
    (node) => node.dataset.room === room.chatId,
  );
  if (first && row && row !== list.firstElementChild) list.prepend(row);
  if (
    old?.chatName === room.chatName &&
    old?.chatMemberId === room.chatMemberId
  )
    return;
  rooms.set(room.chatId, room);
  if (!row) {
    row = document.createElement('button');
    row.dataset.room = room.chatId;
    row.className = 'room';
    if (first) list.prepend(row);
    else list.append(row);
  }
  row.textContent = room.chatName || 'Chat';
  row.onclick = () => openRoom(room);
}
async function sync(epoch: number) {
  if (epoch !== session) return;
  try {
    const update = await api.request({ RequestType: 'get_chat_update' });
    if (epoch !== session) return;
    for (const room of update.ChatData || [])
      updateRoom(
        {
          chatId: room.ChatId,
          chatMemberId: room.ChatMemberId,
          chatName: room.ChatName,
        },
        true,
      );
    await conversation.poll();
    if (Date.now() - lastHeartbeat >= 10000 && epoch === session) {
      await api.heartbeat();
      lastHeartbeat = Date.now();
    }
  } catch (error) {
    if (epoch !== session) return;
    if (/disconnect|socket|timeout|timed out|connection/i.test(String(error))) {
      el('connectForm').hidden = true;
      el('status').textContent = 'Reconnecting';
      show('connect');
      await retryConnection(epoch);
      return;
    } else notify(errorText(error));
  }
  if (epoch === session) polling = setTimeout(() => void sync(epoch), 1000);
}
async function retryConnection(epoch: number) {
  if (epoch !== session) return;
  try {
    await api.connect(server);
    const list = await api.rooms();
    if (epoch !== session) return;
    list.forEach((room) => updateRoom(room));
    conversation.reconnect();
    show('main');
    void sync(epoch);
  } catch {
    if (epoch === session)
      polling = setTimeout(() => void retryConnection(epoch), 10000);
  }
}
let lastHeartbeat = 0;
async function signedIn(user: Account) {
  const epoch = ++session;
  account = user;
  rooms.clear();
  el('rooms').replaceChildren();
  directory();
  el('settings').hidden = true;
  show('main');
  try {
    const initial = await api.rooms();
    if (epoch === session) initial.forEach((room) => updateRoom(room));
  } catch (error) {
    if (epoch === session) notify(errorText(error));
  }
  void sync(epoch);
}
function loginPage() {
  for (const name of ['loginForm', 'credentials', 'profile']) {
    form(name).reset();
    form(name).querySelector('output')!.textContent = '';
  }
  show('login');
  form('loginForm').querySelector('input')?.focus();
}
function submit(id: string, work: () => Promise<void>) {
  const node = form(id);
  let busy = false;
  node.onsubmit = async (event) => {
    event.preventDefault();
    if (busy) return;
    busy = true;
    node.inert = true;
    node.setAttribute('aria-busy', 'true');
    const error = node.querySelector('output');
    if (error) error.textContent = '';
    try {
      await work();
    } catch (e) {
      if (error) error.textContent = errorText(e);
      else notify(errorText(e));
    } finally {
      busy = false;
      node.inert = false;
      node.removeAttribute('aria-busy');
    }
  };
}
document
  .querySelectorAll<HTMLElement>('[data-lang]')
  .forEach((node) => (node.textContent = lang[node.dataset.lang!]));
button('min').onclick = () => void api.control('minimize');
button('max').onclick = () => void api.control('maximize');
function closePage() {
  if (mode === 'register') show('login');
  else void api.control('close');
}
button('close').onclick = closePage;
button('exit').onclick = () => void api.control('close');
el('titlebar').ondblclick = (event) => {
  if (mode === 'main' && !(event.target as Element).closest('button'))
    void api.control('maximize');
};
function validateAddress() {
  const field = input('address');
  let valid = false;
  try {
    serverOrigin(field.value);
    valid = true;
  } catch {
    /* still typing */
  }
  field.classList.toggle('valid', valid);
  field.classList.toggle('invalid', !!field.value && !valid);
  button('connectButton').disabled = !valid;
}
input('address').oninput = validateAddress;
submit('connectForm', async () => {
  server = input('address').value.trim();
  el('status').textContent = 'Connecting';
  el('status').classList.add('animated');
  try {
    await api.connect(server);
  } catch {
    el('status').textContent = 'Connection Failed';
    return;
  } finally {
    el('status').classList.remove('animated');
  }
  let saved: Account | null = null;
  try {
    saved = await api.resume();
  } catch {
    /* Login form also handles expired saved credentials. */
  }
  if (saved) await signedIn(saved);
  else loginPage();
});
submit('loginForm', async () => {
  const { username, password } = fields('loginForm');
  if (!username.trim() || !password.trim()) throw Error(lang.uname_pwd_empty);
  const user = await api.login(username.trim(), password);
  form('loginForm').reset();
  await signedIn(user);
});
button('createLink').onclick = () => {
  form('credentials').reset();
  form('profile').reset();
  form('credentials').querySelector('output')!.textContent = form(
    'profile',
  ).querySelector('output')!.textContent = '';
  form('credentials').hidden = false;
  form('profile').hidden = true;
  show('register');
};
document
  .querySelectorAll<HTMLButtonElement>('.cancel')
  .forEach((btn) => (btn.onclick = () => show('login')));
submit('credentials', async () => {
  const { username, password, confirm } = fields('credentials');
  if (!username.trim() || !password.trim()) throw Error(lang.uname_pwd_empty);
  if (!/^[a-z0-9._]{2,}$/i.test(username.trim()))
    throw Error(lang.bad_username);
  if (password.trim() !== confirm.trim()) throw Error(lang.pwd_not_match);
  form('credentials').hidden = true;
  form('profile').hidden = false;
  form('profile').querySelector('input')?.focus();
});
button('back').onclick = () => {
  form('profile').hidden = true;
  form('credentials').hidden = false;
};
submit('profile', async () => {
  const { username, password } = fields('credentials'),
    { nickname, gender } = fields('profile');
  await api.register(
    username.trim().toLowerCase(),
    password,
    nickname.trim(),
    Number(gender),
  );
  loginPage();
  notify('Account created!');
});
button('find').onclick = () => {
  if (activeRoom) directory();
  input('keyword').focus();
};
submit('searchForm', async () => {
  const keyword = input('keyword').value.trim();
  if (!keyword) return;
  const version = ++directoryVersion,
    users = await api.search(keyword);
  if (version !== directoryVersion) return;
  const list = el('results');
  list.replaceChildren();
  for (const user of users.reverse()) {
    const row = document.createElement('div');
    row.className = 'result';
    row.tabIndex = 0;
    const name = document.createElement('span');
    name.textContent = user.username;
    const add = actionButton('Add friend', 'glyph addIcon');
    add.disabled = true;
    const open = actionButton('Open direct message', 'glyph chatIcon');
    open.onclick = async () => {
      open.disabled = true;
      try {
        const room = await api.open(user.accountId);
        if (version === directoryVersion) {
          updateRoom(room, true);
          openRoom(room);
        }
      } catch (error) {
        if (version === directoryVersion) notify(errorText(error));
      } finally {
        open.disabled = false;
      }
    };
    row.append(name, add, open);
    list.append(row);
  }
});
button('settingsButton').onclick = () => {
  el('actions').hidden = true;
  el('settings').hidden = false;
  button('closeSettings').focus();
};
button('closeSettings').onclick = () => (el('settings').hidden = true);
const confirmation = el<HTMLDialogElement>('confirmLogout');
button('logout').onclick = () => {
  confirmation.returnValue = 'cancel';
  confirmation.showModal();
};
confirmation.onclose = async () => {
  if (confirmation.returnValue !== 'logout') return;
  try {
    await api.logout();
  } catch (error) {
    notify(errorText(error));
    return;
  }
  session++;
  clearTimeout(polling);
  directory();
  rooms.clear();
  account = undefined;
  loginPage();
};
const splitter = el('splitter');
splitter.onpointerdown = (event) => splitter.setPointerCapture(event.pointerId);
splitter.onpointermove = (event) => {
  if (splitter.hasPointerCapture(event.pointerId))
    el('sidebar').style.width =
      Math.min(innerWidth - 200, Math.max(200, event.clientX - 55)) + 'px';
};
show('connect');
void api
  .server()
  .then((saved) => {
    input('address').value = saved;
    validateAddress();
    input('address').focus();
  })
  .catch((error) => notify(errorText(error)));
