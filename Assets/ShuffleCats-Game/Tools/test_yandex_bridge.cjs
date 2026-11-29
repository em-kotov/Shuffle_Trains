// Run with: node Tools/test_yandex_bridge.cjs (no packages required).
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const { test } = require('node:test');
const source = fs.readFileSync(path.join(__dirname, '../Plugins/WebGL/YandexGames.jslib'), 'utf8');

const callbacks = {
  Focus: 'TestOnBrowserFocusChanged',
  Pause: 'TestOnGameApiPause',
  Resume: 'TestOnGameApiResume',
  Initialized: 'TestOnSdkInitialized',
  InitFailed: 'TestOnSdkFailed',
  AdOpened: 'TestOnAdvOpened',
  AdClosed: 'TestOnAdvClosed',
  DataSaved: 'TestOnDataSaved',
  DataLoaded: 'TestOnDataLoaded',
  Leaderboard: 'TestOnLeaderboardResult',
  AuthDialog: 'TestOnAuthDialogState',
};

const leaderboardSource = fs.readFileSync(path.join(__dirname, '../Plugins/WebGL/YandexLeaderboard.jslib'), 'utf8');

function events() {
  const listeners = new Map();
  return {
    addEventListener(name, fn) {
      if (!listeners.has(name)) listeners.set(name, new Set());
      listeners.get(name).add(fn);
    },
    removeEventListener(name, fn) { listeners.get(name)?.delete(fn); },
    emit(name) { for (const fn of listeners.get(name) || []) fn(); },
    count(name) { return listeners.get(name)?.size || 0; }
  };
}

function setup({ hidden = false, focused = true, missing = false, delayedMessages = false } = {}) {
  const window = events();
  const document = Object.assign(events(), { hidden, focused, hasFocus() { return this.focused; } });
  const platform = events();
  const messages = [];
  const timers = [];
  const intervals = new Map();
  let intervalId = 0;
  let resolvePlayer;
  const player = new Promise(resolve => { resolvePlayer = resolve; });
  const ads = {};
  const sdk = {
    on: platform.addEventListener,
    off: platform.removeEventListener,
    getPlayer: () => player,
    adv: {
      showFullscreenAdv: options => { ads.fullscreen = options.callbacks; },
    }
  };
  const context = {
    window, document, LibraryManager: { library: {} },
    mergeInto: Object.assign, UTF8ToString: value => value,
    setTimeout: fn => { timers.push(fn); },
    setInterval: fn => { intervals.set(++intervalId, fn); return intervalId; },
    clearInterval: id => { intervals.delete(id); }
  };
  const receive = (target, method, value) => {
    assert.equal(target, 'TestReceiver');
    messages.push([method, value]);
  };
  if (!delayedMessages) context.SendMessage = receive;
  if (!missing) context.YaGames = { init: () => Promise.resolve(sdk) };
  vm.runInNewContext(source, context);
  vm.runInNewContext(leaderboardSource, context);
  const api = context.LibraryManager.library;
  api.YG_Init('TestReceiver', JSON.stringify(callbacks));
  const pollFocus = () => { for (const fn of intervals.values()) fn(); };
  return { window, document, platform, sdk, messages, timers, intervals, pollFocus, ads, api, resolvePlayer, receive };
}

const flush = () => new Promise(resolve => setImmediate(resolve));

test('subscribes before player data resolves and handles startup ads', async () => {
  const h = setup();
  await flush();
  assert.equal(h.platform.count('game_api_pause'), 1);
  assert.equal(h.platform.count('game_api_resume'), 1);
  assert.equal(h.messages.some(([name]) => name === callbacks.Initialized), false);
  h.platform.emit('game_api_pause');
  h.platform.emit('game_api_resume');
  assert.deepEqual(h.messages.slice(-2), [[callbacks.Pause, ''], [callbacks.Resume, '']]);
  h.resolvePlayer({});
  await flush();
  assert.deepEqual(h.messages.at(-1), [callbacks.Initialized, '']);
});

test('initial background state, switching tabs, minimizing, and window focus without SDK', () => {
  const h = setup({ hidden: true, missing: true });
  assert.deepEqual(h.messages[0], [callbacks.Focus, '0']);
  h.window.emit('focus');
  assert.deepEqual(h.messages.filter(([name]) => name === callbacks.Focus), [[callbacks.Focus, '0']]);
  h.document.hidden = false;
  h.document.emit('visibilitychange');
  assert.deepEqual(h.messages.at(-1), [callbacks.Focus, '1']);
  h.document.focused = false;
  h.window.emit('blur');
  assert.deepEqual(h.messages.at(-1), [callbacks.Focus, '0']);
  h.document.focused = true;
  h.window.emit('focus');
  assert.deepEqual(h.messages.at(-1), [callbacks.Focus, '1']);
  h.document.hidden = true;
  h.document.emit('visibilitychange');
  assert.deepEqual(h.messages.at(-1), [callbacks.Focus, '0']);
});

test('visible but unfocused startup waits for actual document focus', () => {
  const h = setup({ focused: false });
  assert.deepEqual(h.messages[0], [callbacks.Focus, '0']);
  h.document.focused = true;
  h.window.emit('focus');
  assert.deepEqual(h.messages.at(-1), [callbacks.Focus, '1']);
});

test('Alt-Tab pauses a visible page and visibility cannot clear focus loss', () => {
  const h = setup();
  h.document.focused = false;
  h.window.emit('blur');
  assert.equal(h.document.hidden, false);
  assert.deepEqual(h.messages.at(-1), [callbacks.Focus, '0']);
  h.document.hidden = true;
  h.document.emit('visibilitychange');
  h.document.hidden = false;
  h.document.emit('visibilitychange');
  h.window.emit('focus'); // A focus event alone is not proof the document has focus.
  assert.deepEqual(h.messages.at(-1), [callbacks.Focus, '0']);
  h.document.focused = true;
  h.window.emit('focus');
  assert.deepEqual(h.messages.at(-1), [callbacks.Focus, '1']);
});

test('focus polling recovers missed window events without flooding Unity', () => {
  const h = setup({ missing: true });
  h.document.focused = false; // No blur or visibilitychange reaches the iframe.
  h.pollFocus();
  assert.deepEqual(h.messages.at(-1), [callbacks.Focus, '0']);
  const count = h.messages.length;
  for (let i = 0; i < 10; i++) h.pollFocus();
  assert.equal(h.messages.length, count);
  h.document.focused = true; // Also recover a missed focus event on return.
  h.pollFocus();
  assert.deepEqual(h.messages.at(-1), [callbacks.Focus, '1']);
});

test('SDK resume checks focus before releasing the platform pause', async () => {
  const h = setup();
  await flush();
  h.platform.emit('game_api_pause');
  h.document.focused = false;
  h.platform.emit('game_api_resume');
  assert.deepEqual(h.messages.slice(-2), [[callbacks.Focus, '0'], [callbacks.Resume, '']]);
});

test('early events wait for the Unity instance instead of being lost', async () => {
  const h = setup({ hidden: true, delayedMessages: true });
  await flush();
  h.platform.emit('game_api_pause');
  assert.equal(h.messages.length, 0);
  h.window.unityInstance = { SendMessage: h.receive };
  for (const timer of h.timers.splice(0)) timer();
  assert.deepEqual(h.messages, [[callbacks.Focus, '0'], [callbacks.Pause, '']]);
});

test('dispose and reinitialization do not duplicate listeners or deliver old events', async () => {
  const h = setup();
  await flush();
  h.api.YG_Init('TestReceiver', JSON.stringify(callbacks));
  await flush();
  assert.equal(h.platform.count('game_api_pause'), 1);
  assert.equal(h.document.count('visibilitychange'), 1);
  assert.equal(h.intervals.size, 1);
  h.api.YG_Dispose();
  assert.equal(h.intervals.size, 0);
  const count = h.messages.length;
  h.platform.emit('game_api_pause');
  h.document.emit('visibilitychange');
  h.window.emit('blur');
  h.resolvePlayer({});
  await flush();
  assert.equal(h.messages.length, count);
  assert.equal(h.platform.count('game_api_resume'), 0);
});

test('fullscreen ads stay open indefinitely and terminal callbacks complete once', async () => {
  const h = setup();
  await flush();
  h.api.YG_ShowFullscreenAdv();
  h.ads.fullscreen.onOpen();
  // No timer is allowed to infer an ad has closed.
  assert.equal(h.timers.length, 0);
  assert.equal(h.messages.some(([name]) => name === callbacks.AdClosed), false);
  h.ads.fullscreen.onClose(true);
  h.ads.fullscreen.onError(new Error('late error'));
  h.ads.fullscreen.onClose(false);
  assert.deepEqual(h.messages.filter(([name]) => name === callbacks.AdClosed), [[callbacks.AdClosed, '1']]);
});

test('no-fill, offline, thrown SDK errors, and missing SDK all release the ad request', async () => {
  for (const terminal of ['onClose', 'onError', 'onOffline']) {
    const h = setup();
    await flush();
    h.api.YG_ShowFullscreenAdv();
    h.ads.fullscreen[terminal](false);
    assert.deepEqual(h.messages.at(-1), [callbacks.AdClosed, '0']);
  }
  const h = setup();
  await flush();
  h.sdk.adv.showFullscreenAdv = () => { throw new Error('offline'); };
  h.api.YG_ShowFullscreenAdv();
  assert.deepEqual(h.messages.at(-1), [callbacks.AdClosed, '0']);
  const missing = setup({ missing: true });
  missing.api.YG_ShowFullscreenAdv();
  assert.deepEqual(missing.messages.at(-1), [callbacks.AdClosed, '0']);
});

test('both plugins dispatch events registered by Unity to string receivers', () => {
  const scripts = path.join(__dirname, '../Scripts/Yandex');
  const bridge = fs.readFileSync(path.join(scripts, 'YandexBridge.cs'), 'utf8');
  const registration = fs.readFileSync(path.join(scripts, 'YandexCallbacks.cs'), 'utf8');
  const eventsSent = new Set(Array.from((source + leaderboardSource).matchAll(/(?:send|ygSend)\("([A-Za-z]+)"/g),
    match => match[1]));
  const eventsRegistered = new Set();
  for (const [, event, method] of registration.matchAll(/(\w+) = nameof\(YandexBridge\.(\w+)\)/g)) {
    eventsRegistered.add(event);
    assert.match(bridge, new RegExp(`public void ${method}\\(string `));
  }
  assert.deepEqual(eventsRegistered, eventsSent);
});

test('cloud saves acknowledge the SDK write and return the stored hint choice', async () => {
  const h = setup();
  let stored;
  h.resolvePlayer({
    setData: async (data, flush) => { assert.equal(flush, true); stored = data; },
    getData: async () => stored
  });
  await flush();
  const snapshot = { version: 4, hintsEnabled: false, hintsChangedAt: 100 };
  h.api.YG_SaveData(11, JSON.stringify(snapshot));
  await flush();
  assert.deepEqual(h.messages.at(-1), [callbacks.DataSaved, '11\n1']);
  h.api.YG_LoadData(12);
  await flush();
  assert.deepEqual(h.messages.at(-1), [callbacks.DataLoaded, "12\n" + JSON.stringify(snapshot)]);
  h.window.ygPlayer.setData = async () => { throw new Error('offline'); };
  h.api.YG_SaveData(13, JSON.stringify(snapshot));
  await flush();
  assert.deepEqual(h.messages.at(-1), [callbacks.DataSaved, '13\n0']);
});

test('leaderboard replies use the receiver registered by Unity at initialization', async () => {
  const h = setup({ missing: true });
  h.api.YG_LeaderboardRequest(JSON.stringify({ id: 73, name: 'levelsCompleted', action: 'read' }));
  await flush();
  const [method, payload] = h.messages.at(-1);
  assert.equal(method, callbacks.Leaderboard);
  assert.equal(JSON.parse(payload).id, 73);
});
