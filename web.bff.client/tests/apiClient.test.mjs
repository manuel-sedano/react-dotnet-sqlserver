import test from 'node:test';
import assert from 'node:assert/strict';
import { apiRequest, ApiError } from '../app/services/apiClient.ts';

function fakeFetch(t, implementation) {
  const previous = globalThis.fetch;
  globalThis.fetch = implementation;
  t.after(() => { globalThis.fetch = previous; });
}

test('list preserves pagination query and metadata without fetching CSRF', async t => {
  const body = { data: [{ idRegistro: 2 }], meta: { page: 2, limit: 1, total: 3, totalPages: 3 } };
  fakeFetch(t, async (url, options) => {
    assert.equal(url, '/bff/api/v1/registros?page=2&limit=1');
    assert.equal(options.method, 'GET');
    assert.equal(options.headers['X-CSRF-TOKEN'], undefined);
    assert.equal(options.credentials, 'same-origin');
    return Response.json(body);
  });
  assert.deepEqual(await apiRequest('v1/registros?page=2&limit=1'), body);
});

test('mutation obtains CSRF from same origin and accepts 204', async t => {
  const calls = [];
  fakeFetch(t, async (url, options) => {
    calls.push(url);
    if (url === '/.auth/csrf') return Response.json({ token: 'test-csrf' });
    assert.equal(options.headers['X-CSRF-TOKEN'], 'test-csrf');
    assert.equal(options.headers.Authorization, undefined);
    assert.equal(options.method, 'PATCH');
    assert.equal(options.body, '{"nombre":"updated"}');
    return new Response(null, { status: 204 });
  });
  assert.equal(await apiRequest('v1/registros/1', { method: 'PATCH', body: { nombre: 'updated' } }), undefined);
  assert.deepEqual(calls, ['/.auth/csrf', '/bff/api/v1/registros/1']);
});

test('rejects traversal and external paths before making a request', async t => {
  fakeFetch(t, () => { assert.fail('unexpected network request'); });
  for (const path of ['https://example.test', 'v1/../health', 'v1/%2e%2e/health', 'v1/registros#x']) {
    await assert.rejects(apiRequest(path), /Ruta de API inválida/);
  }
});

test('handles 403 and validation ProblemDetails without exposing internal detail', async t => {
  fakeFetch(t, async () => Response.json({ detail: 'internal exception' }, { status: 403 }));
  await assert.rejects(apiRequest('v1/registros'), error => error instanceof ApiError && error.status === 403 && !error.message.includes('internal'));
  globalThis.fetch = async () => Response.json({ messages: [{ message: 'Nombre requerido.' }], detail: 'internal exception' }, { status: 400, headers: { CorrelationId: 'trace-test' } });
  await assert.rejects(apiRequest('v1/registros'), error => error.status === 400 && error.message.includes('Nombre requerido.') && error.message.includes('trace-test') && !error.message.includes('internal'));
});
