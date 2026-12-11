import { contextBridge, ipcRenderer } from 'electron';
import type { Desktop } from './protocol';
const invoke = (name: keyof Desktop, ...args: unknown[]) =>
  ipcRenderer.invoke('uchat:' + name, ...args);
const desktop: Desktop = {
  server: () => invoke('server'),
  connect: (address) => invoke('connect', address),
  resume: () => invoke('resume'),
  login: (user, pwd) => invoke('login', user, pwd),
  register: (user, pwd, name, gender) =>
    invoke('register', user, pwd, name, gender),
  logout: () => invoke('logout'),
  search: (keyword) => invoke('search', keyword),
  rooms: () => invoke('rooms'),
  open: (target) => invoke('open', target),
  request: (data) => invoke('request', data),
  heartbeat: () => invoke('heartbeat'),
  layout: (mode) => invoke('layout', mode),
  control: (action) => invoke('control', action),
  copy: (value) => invoke('copy', value),
};
contextBridge.exposeInMainWorld('uchat', desktop);
