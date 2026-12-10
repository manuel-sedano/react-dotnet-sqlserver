import assert from 'node:assert/strict';
import { after, before, test } from 'node:test';
import { JSDOM, VirtualConsole } from 'jsdom';
import { createServer } from 'vite';
import React, { act } from 'react';
import { createRoot } from 'react-dom/client';
import { createMemoryRouter, RouterProvider } from 'react-router';
import { ThemeProvider, createTheme } from '@mui/material';

process.env.VITE_APP_NAME = 'Application Shell Test';

let dom;
let vite;
let App;
let Home;
let navigationErrors = [];

before(async () => {
  const virtualConsole = new VirtualConsole();
  virtualConsole.on('jsdomError', error => navigationErrors.push(error));
  dom = new JSDOM('<!doctype html><html><body><div id="root"></div></body></html>', {
    url: 'http://shell.test/',
    pretendToBeVisual: true,
    virtualConsole,
  });

  Object.assign(globalThis, {
    window: dom.window,
    document: dom.window.document,
    HTMLElement: dom.window.HTMLElement,
    SVGElement: dom.window.SVGElement,
    SVGSVGElement: dom.window.SVGSVGElement,
    DocumentFragment: dom.window.DocumentFragment,
    ShadowRoot: dom.window.ShadowRoot,
    HTMLFormElement: dom.window.HTMLFormElement,
    MutationObserver: dom.window.MutationObserver,
    Event: dom.window.Event,
    MouseEvent: dom.window.MouseEvent,
    XMLHttpRequest: dom.window.XMLHttpRequest,
    getComputedStyle: dom.window.getComputedStyle,
  });
  Object.defineProperty(globalThis, 'navigator', {
    value: dom.window.navigator,
    configurable: true,
  });
  globalThis.IS_REACT_ACT_ENVIRONMENT = true;
  window.matchMedia ??= () => ({
    matches: false,
    addEventListener() {},
    removeEventListener() {},
    addListener() {},
    removeListener() {},
  });
  globalThis.ResizeObserver ??= class { observe() {} unobserve() {} disconnect() {} };

  vite = await createServer({
    root: new URL('..', import.meta.url).pathname,
    configFile: false,
    resolve: { alias: { '~': new URL('../app', import.meta.url).pathname } },
    server: { middlewareMode: true },
    appType: 'spa',
  });
  ({ default: App } = await vite.ssrLoadModule('/app/root.tsx'));
  ({ default: Home } = await vite.ssrLoadModule('/app/pages/home.tsx'));
});

after(async () => {
  await vite?.close();
  dom?.window.close();
});

function profile(permissions = []) {
  return {
    id: 'person-1', name: 'Ada Lovelace', email: 'ada@example.test', permissions, roles: [],
  };
}

function mockFetch(t, implementation) {
  const previous = globalThis.fetch;
  globalThis.fetch = implementation;
  t.after(() => { globalThis.fetch = previous; });
}

async function flushReact() {
  await act(async () => {
    await Promise.resolve();
    await Promise.resolve();
    await Promise.resolve();
  });
}

async function renderShell(t, fetchImplementation) {
  document.body.innerHTML = '<div id="root"></div>';
  mockFetch(t, fetchImplementation);
  const router = createMemoryRouter([
    {
      path: '/', element: React.createElement(App),
      children: [{ index: true, element: React.createElement(Home) }],
    },
  ], { initialEntries: ['/'] });
  const root = createRoot(document.getElementById('root'));
  t.after(async () => {
    await act(async () => root.unmount());
    router.dispose();
  });
  await act(async () => {
    root.render(React.createElement(
      ThemeProvider,
      { theme: createTheme({ colorSchemes: { dark: true } }) },
      React.createElement(RouterProvider, { router }),
    ));
  });
  await flushReact();
  return root;
}

function textPresent(value) {
  return document.body.textContent.includes(value);
}

test('subtask-4-1-T1: renders the authenticated branded application shell', async t => {
  let resolveSession;
  mockFetch(t, url => {
    assert.equal(url, '/.auth/me');
    return new Promise(resolve => { resolveSession = resolve; });
  });
  document.body.innerHTML = '<div id="root"></div>';
  const router = createMemoryRouter([{ path: '/', element: React.createElement(App), children: [{ index: true, element: React.createElement(Home) }] }]);
  const root = createRoot(document.getElementById('root'));
  t.after(async () => { await act(async () => root.unmount()); router.dispose(); });
  await act(async () => root.render(React.createElement(ThemeProvider, { theme: createTheme({ colorSchemes: { dark: true } }) }, React.createElement(RouterProvider, { router }))));

  await act(async () => { resolveSession(Response.json(profile())); });
  await flushReact();

  assert.ok(document.querySelector('[aria-label="menu"]'));
  assert.ok(document.querySelector('input[type="checkbox"]'));
  assert.ok(textPresent('Application Shell Test'));
  assert.ok(textPresent('Ada Lovelace'));
  assert.ok(textPresent('ada@example.test'));
  assert.ok(textPresent('Bienvenido a la aplicación!'));
  assert.ok(textPresent('YPF'));
  assert.ok(document.querySelector('[style*="width: 150px"]'));
});

test('subtask-4-1-T2: exposes authorized Registros drawer and home entries', async t => {
  await renderShell(t, async () => Response.json(profile(['registros.read'])));

  await act(async () => document.querySelector('[aria-label="menu"]').click());
  await flushReact();

  const registrosLinks = [...document.querySelectorAll('a[href="/registros"]')];
  assert.ok(registrosLinks.some(link => link.textContent.includes('Registros')));
  assert.ok(registrosLinks.some(link => link.textContent.includes('Probar conexión y registros')));
});

test('subtask-4-1-T3: omits Registros navigation and entry for an unauthorized session', async t => {
  await renderShell(t, async () => Response.json(profile()));

  await act(async () => document.querySelector('[aria-label="menu"]').click());
  await flushReact();

  assert.equal(document.querySelectorAll('a[href="/registros"]').length, 0);
  assert.ok(document.querySelector('[aria-label="menu"]'));
  assert.ok(textPresent('Ada Lovelace'));
});

test('subtask-4-1-T4: presents authentication failure states and redirects unauthenticated sessions', async t => {
  await renderShell(t, async () => new Response(null, { status: 403 }));
  assert.ok(textPresent('Acceso restringido'));

  await renderShell(t, async () => new Response(null, { status: 500 }));
  assert.ok(textPresent('Ocurrió un error inesperado durante el proceso de autenticación del usuario.'));
  assert.ok(textPresent('Reintentar'));

  navigationErrors = [];
  await renderShell(t, async () => new Response(null, { status: 401 }));
  assert.ok(navigationErrors.some(error => error.message.includes('navigation')));
});

test('subtask-4-1-T5: submits CSRF-protected BFF logout without a bearer token', async t => {
  await renderShell(t, async url => {
    if (url === '/.auth/me') return Response.json(profile());
    if (url === '/.auth/csrf') return Response.json({ token: 'logout-csrf-token' });
    assert.fail(`unexpected request: ${url}`);
  });
  const submitted = [];
  const originalSubmit = HTMLFormElement.prototype.submit;
  HTMLFormElement.prototype.submit = function submit() { submitted.push(this); };
  t.after(() => { HTMLFormElement.prototype.submit = originalSubmit; });

  const userButton = [...document.querySelectorAll('button')].find(button => button.textContent.includes('Ada Lovelace'));
  assert.ok(userButton);
  await act(async () => userButton.click());
  await flushReact();
  const logoutButton = [...document.querySelectorAll('button, [role="button"], [role="menuitem"]')].find(element => element.textContent.includes('Cerrar sesión'));
  assert.ok(logoutButton);
  await act(async () => logoutButton.click());
  await flushReact();

  assert.equal(submitted.length, 1);
  const [form] = submitted;
  assert.equal(form.method.toUpperCase(), 'POST');
  assert.equal(form.action, 'http://shell.test/.auth/end-session');
  assert.equal(form.querySelector('input[name="__RequestVerificationToken"]').value, 'logout-csrf-token');
  assert.equal(form.querySelector('[name="Authorization"]'), null);
  assert.equal(form.getAttribute('Authorization'), null);
});
