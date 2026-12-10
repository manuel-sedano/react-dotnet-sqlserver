import test from 'node:test';
import assert from 'node:assert/strict';
import { apiRequest, ApiError } from '../app/services/apiClient.ts';

function fakeFetch(t, implementation) {
  const previous = globalThis.fetch;
  globalThis.fetch = implementation;
  t.after(() => { globalThis.fetch = previous; });
}

test('subtask-3-1-01: task-list request uses the SPA-relative versioned task endpoint and retains pagination/query parameters', async t => {
  const envelope = {
    data: [{ id: 'task-2', title: 'Pay invoice', completed: false }],
    meta: { page: 2, limit: 25, total: 1, totalPages: 1 },
  };
  let calls = 0;
  fakeFetch(t, async (url, options) => {
    calls += 1;
    assert.equal(url, '/api/v1/tasks?page=2&limit=25');
    assert.equal(options.method, 'GET');
    assert.equal(options.credentials, 'same-origin');
    assert.equal(options.headers['X-CSRF-TOKEN'], undefined);
    return Response.json(envelope);
  });

  assert.deepEqual(await apiRequest('v1/tasks?page=2&limit=25'), envelope);
  assert.equal(calls, 1);
});

test('subtask-3-1-02: task mutations forward supported method and JSON payload after CSRF acquisition', async t => {
  const calls = [];
  const mutations = [
    { path: 'v1/tasks', method: 'POST', body: { title: 'Write tests' } },
    { path: 'v1/tasks/task-1', method: 'PUT', body: { title: 'Write focused tests', completed: false } },
    { path: 'v1/tasks/task-1/completion', method: 'PATCH', body: { completed: true } },
    { path: 'v1/tasks/task-1', method: 'DELETE', body: undefined },
  ];
  fakeFetch(t, async (url, options = {}) => {
    calls.push({ url, options });
    if (url === '/.auth/csrf') {
      assert.equal(options.credentials, 'same-origin');
      return Response.json({ token: 'csrf-token' });
    }
    assert.equal(options.credentials, 'same-origin');
    assert.equal(options.headers['X-CSRF-TOKEN'], 'csrf-token');
    assert.equal(options.headers.Authorization, undefined);
    return new Response(null, { status: 204 });
  });

  for (const mutation of mutations) {
    assert.equal(await apiRequest(mutation.path, mutation), undefined);
  }

  assert.deepEqual(calls.map(call => call.url), [
    '/.auth/csrf', '/api/v1/tasks',
    '/.auth/csrf', '/api/v1/tasks/task-1',
    '/.auth/csrf', '/api/v1/tasks/task-1/completion',
    '/.auth/csrf', '/api/v1/tasks/task-1',
  ]);
  for (let index = 0; index < mutations.length; index += 1) {
    const request = calls[index * 2 + 1].options;
    const mutation = mutations[index];
    assert.equal(request.method, mutation.method);
    assert.equal(request.body, mutation.body === undefined ? undefined : JSON.stringify(mutation.body));
    assert.equal(request.headers['Content-Type'], mutation.body === undefined ? undefined : 'application/json');
  }
});

test('subtask-3-1-03: validation and missing-task ProblemDetails remain observable as safe client errors', async t => {
  fakeFetch(t, async url => {
    if (url === '/.auth/csrf') return Response.json({ token: 'csrf-token' });
    if (url === '/api/v1/tasks') {
      return Response.json(
        { messages: [{ message: 'El título es obligatorio.' }], detail: 'database connection string: secret' },
        { status: 400, headers: { CorrelationId: 'validation-trace' } },
      );
    }
    assert.equal(url, '/api/v1/tasks/missing');
    return Response.json(
      { title: 'Task not found', detail: 'internal lookup diagnostics' },
      { status: 404, headers: { CorrelationId: 'missing-trace' } },
    );
  });

  await assert.rejects(apiRequest('v1/tasks', { method: 'POST', body: { title: '' } }), error =>
    error instanceof ApiError && error.status === 400 && error.correlationId === 'validation-trace' &&
    error.message.includes('El título es obligatorio.') && error.message.includes('validation-trace') &&
    !error.message.includes('database connection string'));
  await assert.rejects(apiRequest('v1/tasks/missing'), error =>
    error instanceof ApiError && error.status === 404 && error.correlationId === 'missing-trace' &&
    error.message.includes('Recurso no encontrado.') && error.message.includes('missing-trace') &&
    !error.message.includes('internal lookup diagnostics'));
});

test('subtask-3-1-04: client rejects non-versioned, traversal, fragment, and external task paths before network activity', async t => {
  let fetchCalls = 0;
  fakeFetch(t, async () => {
    fetchCalls += 1;
    throw new Error('fetch must not be called for an invalid API path');
  });

  for (const path of ['tasks', 'v1/../tasks', 'v1/%2e%2e/tasks', 'v1/tasks#section', 'https://upstream.example/v1/tasks']) {
    await assert.rejects(apiRequest(path), /Ruta de API inválida/);
  }
  assert.equal(fetchCalls, 0);
});
