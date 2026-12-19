const baseUrl = import.meta.env.VITE_API_BASE_URL;

const RefreshTokenKey = 'syriashop.refreshToken';

let accessToken = null;
let refreshInFlight = null;
let onSessionLost = () => {};

// sessionStorage holds the refresh token only for this local portfolio slice.
// Production would use an httpOnly cookie, which requires an API change and is out of scope here.

export class ApiError extends Error {
  constructor(status, title, detail, errors) {
    super(detail || (errors && Object.values(errors).flat().join(' ')) || title || `Request failed (${status}).`);
    this.name = 'ApiError';
    this.status = status;
    this.title = title;
    this.detail = detail;
    this.errors = errors;
  }
}

function endpoint(path) {
  if (!baseUrl) {
    throw new Error('VITE_API_BASE_URL is not set. Copy client/.env.example to client/.env.');
  }

  return `${baseUrl.replace(/\/$/, '')}${path}`;
}

function setTokens(tokens) {
  accessToken = tokens?.accessToken ?? null;

  if (tokens?.refreshToken) {
    sessionStorage.setItem(RefreshTokenKey, tokens.refreshToken);
  }
}

export function setSessionLostHandler(handler) {
  onSessionLost = handler;
}

export function hasSession() {
  return Boolean(accessToken || sessionStorage.getItem(RefreshTokenKey));
}

export function clearSession() {
  accessToken = null;
  sessionStorage.removeItem(RefreshTokenKey);
}

async function readBody(response) {
  const text = await response.text();

  if (!text) {
    return null;
  }

  try {
    return JSON.parse(text);
  } catch {
    return { detail: text };
  }
}

function toApiError(response, body) {
  return new ApiError(response.status, body?.title, body?.detail, body?.errors);
}

async function send(path, { method = 'GET', body, authenticated = true, signal } = {}) {
  const response = await fetch(endpoint(path), {
    method,
    signal,
    headers: {
      ...(body === undefined ? {} : { 'Content-Type': 'application/json' }),
      ...(authenticated && accessToken ? { Authorization: `Bearer ${accessToken}` } : {}),
    },
    body: body === undefined ? undefined : JSON.stringify(body),
  });
  const payload = await readBody(response);

  if (!response.ok) {
    throw toApiError(response, payload);
  }

  return payload;
}

async function refreshSession() {
  const refreshToken = sessionStorage.getItem(RefreshTokenKey);

  if (!refreshToken) {
    clearSession();
    onSessionLost();
    return false;
  }

  try {
    const tokens = await send('/api/auth/refresh', {
      method: 'POST',
      body: { refreshToken },
      authenticated: false,
    });
    setTokens(tokens);
    return true;
  } catch {
    clearSession();
    onSessionLost();
    return false;
  }
}

export async function restoreSession() {
  if (!hasSession()) {
    return false;
  }

  return refreshSession();
}

async function request(path, options = {}) {
  try {
    return await send(path, options);
  } catch (error) {
    const canRefresh = error instanceof ApiError
      && error.status === 401
      && options.authenticated !== false
      && Boolean(sessionStorage.getItem(RefreshTokenKey));

    if (canRefresh) {
      refreshInFlight ??= refreshSession();

      try {
        if (await refreshInFlight) {
          return await send(path, options);
        }
      } finally {
        refreshInFlight = null;
      }
    }

    if (error instanceof ApiError && error.status === 401) {
      clearSession();
      onSessionLost();
    }

    throw error;
  }
}

export const api = {
  get: (path, options) => request(path, options),
  post: (path, body, options) => request(path, { ...options, method: 'POST', body }),
  patch: (path, body, options) => request(path, { ...options, method: 'PATCH', body }),
  delete: (path, options) => request(path, { ...options, method: 'DELETE' }),
};

export async function signInWithTokens(tokens) {
  setTokens(tokens);
}

export async function logOut() {
  try {
    await request('/api/auth/logout', { method: 'POST' });
  } catch {
    return false;
  } finally {
    clearSession();
  }
}
