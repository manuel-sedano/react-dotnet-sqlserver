import { apiRequest, type ApiEnvelope } from './apiClient.ts';

/** A task as returned by the task-list API. */
export interface Task {
  id: string;
  title: string;
  completed: boolean;
}

/**
 * A small framework-independent signal. Consumers can read `value` directly or
 * subscribe when they need to update a view.
 */
export interface Signal<T> {
  readonly value: T;
  subscribe(listener: (value: T) => void): () => void;
}

interface WritableSignal<T> extends Signal<T> {
  set(value: T): void;
}

function signal<T>(initialValue: T): WritableSignal<T> {
  let currentValue = initialValue;
  const listeners = new Set<(value: T) => void>();

  return {
    get value() {
      return currentValue;
    },
    set(value: T) {
      currentValue = value;
      listeners.forEach(listener => listener(value));
    },
    subscribe(listener: (value: T) => void) {
      listeners.add(listener);
      return () => listeners.delete(listener);
    },
  };
}

type TaskListRequest = (path: string, options?: { signal?: AbortSignal }) => Promise<ApiEnvelope<Task[]>>;

export interface TaskState {
  readonly tasks: Signal<Task[]>;
  readonly loading: Signal<boolean>;
  readonly error: Signal<string>;
  load(): Promise<void>;
}

function isAbort(error: unknown): boolean {
  return error instanceof Error && error.name === 'AbortError';
}

/**
 * Shared task-list state. A new request supersedes an outstanding one, and
 * only successful responses replace the last confirmed list.
 */
export function createTaskState(request: TaskListRequest = apiRequest): TaskState {
  const tasks = signal<Task[]>([]);
  const loading = signal(false);
  const error = signal('');
  let activeRequest: AbortController | undefined;
  let requestVersion = 0;

  async function load(): Promise<void> {
    activeRequest?.abort();
    const controller = new AbortController();
    activeRequest = controller;
    const version = ++requestVersion;

    loading.set(true);
    error.set('');

    try {
      const response = await request('v1/tasks', { signal: controller.signal });
      if (version === requestVersion) tasks.set(response.data);
    } catch (caught) {
      // Superseded requests are expected and should not create user feedback.
      if (version === requestVersion && !isAbort(caught)) {
        error.set('Unable to load tasks. Please try again.');
      }
    } finally {
      if (version === requestVersion) {
        loading.set(false);
        activeRequest = undefined;
      }
    }
  }

  return { tasks, loading, error, load };
}

/** Application-wide task-list state for task screens to share. */
export const taskState = createTaskState();
