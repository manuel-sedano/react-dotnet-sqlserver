import test from 'node:test';
import assert from 'node:assert/strict';
import { ApiError } from '../app/services/apiClient.ts';
import { createTaskState } from '../app/services/taskState.ts';

function fakeFetch(t, implementation) {
  const previous = globalThis.fetch;
  globalThis.fetch = implementation;
  t.after(() => { globalThis.fetch = previous; });
}

function paginatedTasks(data) {
  return {
    data,
    meta: { page: 1, limit: data.length || 10, total: data.length, totalPages: 1 },
  };
}

test('task-5-1-01: initial authoritative task-list load succeeds through the typed gateway client', async t => {
  const authoritativeTasks = [
    { id: 'second', title: 'Second from server', completed: true },
    { id: 'first', title: 'First from server', completed: false },
  ];
  fakeFetch(t, async (url, options) => {
    assert.equal(url, '/bff/api/v1/tasks');
    assert.equal(options.method, 'GET');
    return Response.json(paginatedTasks(authoritativeTasks));
  });
  const state = createTaskState();

  await state.load();

  assert.equal(state.loading.value, false);
  assert.equal(state.error.value, '');
  assert.deepEqual(state.tasks.value, authoritativeTasks);
});

test('task-5-1-02: successful reload replaces the previously confirmed list in server order', async t => {
  const initialTasks = [
    { id: 'one', title: 'Initial', completed: false },
    { id: 'two', title: 'Completed initially', completed: true },
  ];
  const reloadedTasks = [
    { id: 'two', title: 'Changed on server', completed: false },
    { id: 'three', title: 'New on server', completed: true },
  ];
  let requestNumber = 0;
  fakeFetch(t, async () => Response.json(paginatedTasks(++requestNumber === 1 ? initialTasks : reloadedTasks)));
  const state = createTaskState();

  await state.load();
  await state.load();

  assert.deepEqual(state.tasks.value, reloadedTasks);
  assert.equal(state.tasks.value.some(task => task.id === 'one'), false);
});

test('task-5-1-03: failed initial load exposes actionable feedback and completes loading', async t => {
  fakeFetch(t, async () => {
    throw new ApiError(503, 'No se pudo completar la solicitud (503). CorrelationId: task-trace-01', 'task-trace-01');
  });
  const state = createTaskState();

  await state.load();

  assert.equal(state.loading.value, false);
  assert.deepEqual(state.tasks.value, []);
  assert.equal(state.error.value, 'No se pudo completar la solicitud (503). CorrelationId: task-trace-01');
});

test('task-5-1-04: failed refresh retains the last confirmed task list', async t => {
  const confirmedTasks = [
    { id: 'first', title: 'Keep this order', completed: true },
    { id: 'second', title: 'Still confirmed', completed: false },
  ];
  let requestNumber = 0;
  fakeFetch(t, async () => {
    if (++requestNumber === 1) return Response.json(paginatedTasks(confirmedTasks));
    throw new ApiError(500, 'No se pudo completar la solicitud (500).', 'task-trace-04');
  });
  const state = createTaskState();
  await state.load();
  const lastConfirmedList = state.tasks.value;

  await state.load();

  assert.strictEqual(state.tasks.value, lastConfirmedList);
  assert.deepEqual(state.tasks.value, confirmedTasks);
  assert.equal(state.loading.value, false);
  assert.equal(state.error.value, 'No se pudo completar la solicitud (500).');
});

test('task-5-1-05: a later successful reload clears prior failure feedback', async t => {
  const initiallyConfirmedTasks = [{ id: 'old', title: 'Previously confirmed', completed: false }];
  const recoveredTasks = [
    { id: 'new-complete', title: 'Authoritative completed task', completed: true },
    { id: 'new-open', title: 'Authoritative open task', completed: false },
  ];
  let requestNumber = 0;
  fakeFetch(t, async () => {
    requestNumber += 1;
    if (requestNumber === 1) return Response.json(paginatedTasks(initiallyConfirmedTasks));
    if (requestNumber === 2) throw new ApiError(502, 'No se pudo completar la solicitud (502).', 'task-trace-05');
    return Response.json(paginatedTasks(recoveredTasks));
  });
  const state = createTaskState();
  await state.load();
  await state.load();

  await state.load();

  assert.equal(state.error.value, '');
  assert.equal(state.loading.value, false);
  assert.deepEqual(state.tasks.value, recoveredTasks);
});
