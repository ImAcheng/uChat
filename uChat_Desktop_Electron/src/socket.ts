// The uChat protocol has no correlation ID. Keep one outstanding request per socket.
export class Channel {
  private socket: WebSocket;
  private queue: Promise<void> = Promise.resolve();
  private response?: (data: string | null) => void;
  private constructor(url: string) {
    this.socket = new WebSocket(url);
    this.socket.onmessage = (event) => this.response?.(event.data);
    this.socket.onclose = () => this.response?.(null);
  }
  static async open(url: string) {
    const channel = new Channel(url);
    try {
      await new Promise<void>((resolve, reject) => {
        const timeout = setTimeout(
          () => reject(Error('Connection timed out')),
          10000,
        );
        channel.socket.onopen = () => {
          clearTimeout(timeout);
          resolve();
        };
        channel.socket.onerror = () => {
          clearTimeout(timeout);
          reject(Error('Connection failed'));
        };
      });
      return channel;
    } catch (error) {
      channel.close();
      throw error;
    }
  }
  close() {
    this.socket.close();
    this.response?.(null);
  }
  request<T>(payload: object): Promise<T> {
    const run = this.queue.then(
      () =>
        new Promise<T>((resolve, reject) => {
          if (this.socket.readyState !== WebSocket.OPEN) {
            reject(Error('Disconnected'));
            return;
          }
          const timer = setTimeout(() => this.close(), 15000);
          this.response = (raw) => {
            clearTimeout(timer);
            this.response = undefined;
            try {
              if (raw === null) throw Error('Disconnected');
              const result = JSON.parse(raw);
              if (!(result.Success ?? result.success))
                throw Error(
                  result.Message ?? result.message ?? 'Request failed',
                );
              resolve(result);
            } catch (error) {
              reject(error);
            }
          };
          try {
            this.socket.send(JSON.stringify(payload));
          } catch {
            this.close();
          }
        }),
    );
    this.queue = run.then(
      () => {},
      () => {},
    );
    return run;
  }
}
