export interface ApiEnvelope<T> {
  data: T;
  meta?: { traceId?: string };
}

export interface PaginatedResponse<T> {
  data: T[];
  meta: { page: number; limit: number; total: number; totalPages: number; traceId?: string };
}

interface ProblemDetails {
  title?: string;
  messages?: { message: string; field?: string }[];
  correlationId?: string;
}

export class ApiError extends Error {
  constructor(public readonly status: number, message: string, public readonly correlationId?: string) {
    super(message);
    this.name = 'ApiError';
  }
}

async function ensureSuccess(response: Response): Promise<void> {
  if (response.ok) return;
  if (response.status === 401) {
    window.location.assign('/.auth/login');
    throw new ApiError(401, 'Sesión expirada.');
  }
  if (response.status === 403) throw new ApiError(403, 'No tiene permisos para esta operación (403).');
  const problem: ProblemDetails | null = await response.json().catch(() => null);
  const correlationId = response.headers.get('CorrelationId') ?? problem?.correlationId;
  // Do not display internal exception details or arbitrary upstream error bodies.
  const message = response.status === 400 && Array.isArray(problem?.messages)
    ? problem.messages.map(item => item.message).join(' ')
    : response.status === 404 ? 'Recurso no encontrado.' : `No se pudo completar la solicitud (${response.status}).`;
  throw new ApiError(response.status, correlationId ? `${message} CorrelationId: ${correlationId}` : message, correlationId);
}

export async function getCsrfToken(signal?: AbortSignal): Promise<string> {
  const response = await fetch('/.auth/csrf', { cache: 'no-store', credentials: 'same-origin', signal });
  await ensureSuccess(response);
  const { token } = await response.json() as { token: string };
  return token;
}

type Method = 'GET' | 'HEAD' | 'POST' | 'PUT' | 'PATCH' | 'DELETE';
interface RequestOptions { method?: Method; body?: object; signal?: AbortSignal }

/** Use relative versioned paths such as v1/registros; tokens never leave the BFF. */
export async function apiRequest<T>(path: string, { method = 'GET', body, signal }: RequestOptions = {}): Promise<T> {
  const route = path.split('?')[0];
  if (!/^v[1-9]\d*\/[A-Za-z0-9_-]+(?:\/[A-Za-z0-9_-]+)*$/.test(route) || path.includes('#')) {
    throw new Error('Ruta de API inválida.');
  }
  const headers: Record<string, string> = { Accept: 'application/json' };
  if (method !== 'GET' && method !== 'HEAD') headers['X-CSRF-TOKEN'] = await getCsrfToken(signal);
  if (body !== undefined) headers['Content-Type'] = 'application/json';
  const response = await fetch(`/bff/api/${path}`, {
    method, headers, body: body === undefined ? undefined : JSON.stringify(body),
    cache: 'no-store', credentials: 'same-origin', redirect: 'error', signal,
  });
  await ensureSuccess(response);
  if (response.status === 204 || method === 'HEAD') return undefined as T;
  return await response.json() as T;
}
