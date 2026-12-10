import test from 'node:test';
import assert from 'node:assert/strict';

const { createTaskState } = await import('../app/services/taskState.ts');

function deferred() {
  let resolve;
  let reject;
  const promise = new Promise((promiseResolve, promiseReject) => {
    resolve = promiseResolve;
    reject = promiseReject;
  });
  return { promise, resolve, reject };
}

const confirmedTasks = [
  { id: 'task-2', title: 'Completed second', completed: true },
  { id: 'task-1', title: 'Incomplete first', completed: false },
];

test('task-5-1-01: loads the authoritative list through the versioned gateway-relative path', async () => {
  const response = deferred();
  const calls = [];
  const state = createTaskState(path => {
    calls.push(path);
    return response.promise;
  });

  const loading = state.load();

  assert.deepEqual(calls, ['v1/tasks']);
  assert.equal(state.loading.value, true);
  assert.equal(state.error.value, '');
  assert.deepEqual(state.tasks.value, []);

  response.resolve({ data: confirmedTasks });
  await loading;

  assert.equal(state.loading.value, false);
  assert.equal(state.error.value, '');
  assert.deepEqual(state.tasks.value, confirmedTasks);
});

test('task-5-1-02: publishes an empty confirmed response without synthetic or stale tasks', async () => {
  const state = createTaskState(async () => ({ data: [] }));

  await state.load();

  assert.equal(state.loading.value, false);
  assert.equal(state.error.value, '');
  assert.deepEqual(state.tasks.value, []);
});

test('task-5-1-03: retains the last confirmed ordering and reports an actionable error when refresh fails', async () => {
  const responses = [
    Promise.resolve({ data: confirmedTasks }),
    Promise.reject(new Error('The task service is temporarily unavailable.')),
  ];
  const state = createTaskState(() => responses.shift());

  await state.load();
  await state.load();

  assert.equal(state.loading.value, false);
  assert.deepEqual(state.tasks.value, confirmedTasks);
  assert.equal(typeof state.error.value, 'string');
  assert.ok(state.error.value.trim().length > 0);
  assert.match(state.error.value, /task|try|unable|could not|error/i);
});

test('task-5-1-04: retry clears failure feedback while pending and replaces the confirmed list only after success', async () => {
  const retry = deferred();
  const updatedTasks = [
    { id: 'task-3', title: 'New authoritative task', completed: false },
  ];
  const responses = [
    Promise.resolve({ data: confirmedTasks }),
    Promise.reject(new Error('Request failed.')),
    retry.promise,
  ];
  const state = createTaskState(() => responses.shift());

  await state.load();
  await state.load();
  assert.ok(state.error.value);
  assert.deepEqual(state.tasks.value, confirmedTasks);

  const loading = state.load();
  assert.equal(state.loading.value, true);
  assert.equal(state.error.value, '');
  assert.deepEqual(state.tasks.value, confirmedTasks);

  retry.resolve({ data: updatedTasks });
  await loading;

  assert.equal(state.loading.value, false);
  assert.equal(state.error.value, '');
  assert.deepEqual(state.tasks.value, updatedTasks);
  assert.equal(state.tasks.value.some(task => task.id === 'task-1'), false);
});
