import { app, BrowserWindow, clipboard, ipcMain, nativeImage } from 'electron';
import path from 'node:path';
import started from 'electron-squirrel-startup';
import icon from './assets/icon.png?inline';
import { Service } from './service';
import type { Desktop, WindowMode } from './protocol';

if (started) app.quit();
else
  app.whenReady().then(() => {
    app.setName('uChat');
    let win: BrowserWindow;
    const service = new Service();
    let mode: WindowMode | undefined;
    function layout(next: WindowMode) {
      if (mode === next) return;
      mode = next;
      const main = next === 'main',
        startup = next === 'connect';
      if (win.isMaximized()) win.unmaximize();
      win.setMinimumSize(300, 300);
      win.setResizable(main);
      win.setMaximizable(main);
      win.setContentSize(
        main ? 900 : startup ? 350 : 650,
        main ? 550 : startup ? 350 : 480,
      );
      if (main) win.setMinimumSize(850, 500);
      win.setTitle(
        main
          ? 'uChat'
          : startup
            ? 'uChat Background Services'
            : next === 'login'
              ? 'uChat - Login'
              : 'FormCreateAccount',
      );
      win.center();
    }
    const methods = {
      server: () => service.server(),
      connect: (address) => service.connect(address),
      resume: () => service.resume(),
      login: (user, pwd) => service.login(user, pwd),
      register: (user, pwd, name, gender) =>
        service.register(user, pwd, name, gender),
      logout: () => service.logout(),
      search: (keyword) => service.search(keyword),
      rooms: () => service.rooms(),
      open: (target) => service.open(target),
      request: (data) => service.request(data),
      heartbeat: () => service.heartbeat(),
      layout: async (next) => layout(next),
      copy: async (value) => clipboard.writeText(value),
      control: async (action) => {
        if (action === 'close') win.close();
        if (action === 'minimize') win.minimize();
        if (action === 'maximize' && mode === 'main') {
          if (win.isMaximized()) win.unmaximize();
          else win.maximize();
        }
      },
    } satisfies Desktop;
    for (const [name, method] of Object.entries(methods)) {
      ipcMain.handle('uchat:' + name, (event, ...args) => {
        if (
          event.sender !== win.webContents ||
          event.senderFrame !== win.webContents.mainFrame
        )
          throw Error('Unexpected frame');
        return Reflect.apply(method, methods, args);
      });
    }
    function createWindow() {
      mode = undefined;
      win = new BrowserWindow({
        width: 350,
        height: 350,
        frame: false,
        show: false,
        backgroundColor: '#404040',
        icon: nativeImage.createFromDataURL(icon),
        autoHideMenuBar: true,
        webPreferences: {
          preload: path.join(__dirname, 'preload.cjs'),
          sandbox: true,
          contextIsolation: true,
          nodeIntegration: false,
        },
      });
      layout('connect');
      win.webContents.setWindowOpenHandler(() => ({ action: 'deny' }));
      win.webContents.on('will-navigate', (event) => event.preventDefault());
      win.once('ready-to-show', () => win.show());
      win.once('closed', () => service.close());
      if (MAIN_WINDOW_VITE_DEV_SERVER_URL)
        void win.loadURL(MAIN_WINDOW_VITE_DEV_SERVER_URL);
      else
        void win.loadFile(
          path.join(
            __dirname,
            '../renderer',
            MAIN_WINDOW_VITE_NAME,
            'index.html',
          ),
        );
    }
    createWindow();
    app.on('activate', () => {
      if (!BrowserWindow.getAllWindows().length) createWindow();
    });
  });
app.on('window-all-closed', () => {
  if (process.platform !== 'darwin') app.quit();
});
