import { apiRequest, type PaginatedResponse } from './apiClient.ts';

/** A small observable value suitable for sharing task state without a UI dependency. */
export interface Signal<T> {
  value: T;
}

export interface Task {
  id: string;
  title: string;
  completed: boolean;
}

export interface TaskState {
  readonly tasks: Signal<Task[]>;
  readonly loading: Signal<boolean>;
  readonly error: Signal<string>;
  load(signal?: AbortSignal): Promise<void>;
  refresh(signal?: AbortSignal): Promise<void>;
}

function signal<T>(value: T): Signal<T> {
  return { value };
}

/**
 * Holds the confirmed task list returned by the gateway. Failed requests never
 * replace that list, so a refresh cannot discard data that is still usable.
 */
export function createTaskState(): TaskState {
  const tasks = signal<Task[]>([]);
  const loading = signal(false);
  const error = signal('');
  let latestRequest = 0;

  async function load(requestSignal?: AbortSignal): Promise<void> {
    const request = ++latestRequest;
    loading.value = true;
    error.value = '';

    try {
      const response = await apiRequest<PaginatedResponse<Task>>('v1/tasks', { signal: requestSignal });
      if (request !== latestRequest || requestSignal?.aborted) return;
      // Preserve the order published by the authoritative API response.
      tasks.value = response.data;
    } catch (cause) {
      if (request !== latestRequest || requestSignal?.aborted) return;
      error.value = cause instanceof Error ? cause.message : 'Error inesperado.';
    } finally {
      if (request === latestRequest && !requestSignal?.aborted) loading.value = false;
    }
  }

  return { tasks, loading, error, load, refresh: load };
}

/** Default shared state for task-list consumers. */
export const taskState = createTaskState();
