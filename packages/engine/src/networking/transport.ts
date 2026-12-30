/** Message pipe. The simulation does not know whether the other end is a socket or the same process. */
export interface Transport<Out, In> {
  send(msg: Out): void;
  onMessage: (msg: In) => void;
  onClose: (why: string) => void;
  close(): void;
}

/**
 * In-process pair for solo play. Messages still pass through JSON, so solo exercises the same
 * serialisation as real multiplayer. Artificial latency is available for testing.
 */
export function loopbackPair<A, B>(latencyMs = 0): [Transport<A, B>, Transport<B, A>] {
  const make = <O, I>(): Transport<O, I> => ({ send: () => {}, onMessage: () => {}, onClose: () => {}, close: () => {} });
  const a = make<A, B>(), b = make<B, A>();
  const deliver = (fn: () => void): void => { if (latencyMs > 0) setTimeout(fn, latencyMs); else queueMicrotask(fn); };
  a.send = (m) => { const s = JSON.stringify(m); deliver(() => b.onMessage(JSON.parse(s) as A)); };
  b.send = (m) => { const s = JSON.stringify(m); deliver(() => a.onMessage(JSON.parse(s) as B)); };
  a.close = b.close = () => { a.onClose('closed'); b.onClose('closed'); };
  return [a, b];
}

/** Browser WebSocket transport. */
export function webSocketTransport<Out, In>(url: string): Promise<Transport<Out, In>> {
  return new Promise((resolve, reject) => {
    const ws = new WebSocket(url);
    const t: Transport<Out, In> = { send: (m) => { if (ws.readyState === 1) ws.send(JSON.stringify(m)); }, onMessage: () => {}, onClose: () => {}, close: () => ws.close() };
    ws.onopen = () => resolve(t);
    ws.onerror = () => reject(new Error('Could not reach the server'));
    ws.onmessage = (e) => t.onMessage(JSON.parse(e.data as string) as In);
    ws.onclose = (e) => t.onClose(e.reason || 'connection lost');
  });
}
