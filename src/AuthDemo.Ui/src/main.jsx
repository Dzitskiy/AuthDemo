import React, { useEffect, useMemo, useState } from 'react';
import { createRoot } from 'react-dom/client';
import './styles.css';

const API_BASE_URL = import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5007';
const TOKEN_STORAGE_KEY = 'auth-demo-token-state';

const demoUsers = [
  { userName: 'admin', password: 'admin', hint: 'Admin, users.delete, reports.read' },
  { userName: 'manager', password: 'manager', hint: 'Manager, reports.read' },
  { userName: 'user', password: 'user', hint: 'User, profile.read' },
];

function loadTokenState() {
  const raw = sessionStorage.getItem(TOKEN_STORAGE_KEY);
  if (!raw) {
    return { accessToken: '', refreshToken: '', expiresAt: '', refreshTokenExpiresAt: '', tokenType: 'Bearer' };
  }

  try {
    return JSON.parse(raw);
  } catch {
    return { accessToken: '', refreshToken: '', expiresAt: '', refreshTokenExpiresAt: '', tokenType: 'Bearer' };
  }
}

function saveTokenState(state) {
  sessionStorage.setItem(TOKEN_STORAGE_KEY, JSON.stringify(state));
}

async function apiRequest(path, options = {}) {
  const headers = new Headers(options.headers);
  if (options.body && !headers.has('Content-Type')) {
    headers.set('Content-Type', 'application/json');
  }
  if (options.token) {
    headers.set('Authorization', `Bearer ${options.token}`);
  }

  const response = await fetch(`${API_BASE_URL}${path}`, {
    method: options.method ?? 'GET',
    headers,
    body: options.body ? JSON.stringify(options.body) : undefined,
    credentials: options.credentials ?? 'include',
  });

  const text = await response.text();
  const data = text ? tryParseJson(text) : null;

  if (!response.ok) {
    const message = data?.detail ?? data?.title ?? response.statusText;
    throw { status: response.status, message, data };
  }

  return { status: response.status, data };
}

function tryParseJson(text) {
  try {
    return JSON.parse(text);
  } catch {
    return text;
  }
}

function decodeJwt(token) {
  if (!token || !token.includes('.')) {
    return null;
  }

  try {
    const payload = token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/');
    const json = decodeURIComponent(
      atob(payload)
        .split('')
        .map((char) => `%${char.charCodeAt(0).toString(16).padStart(2, '0')}`)
        .join(''),
    );
    return JSON.parse(json);
  } catch {
    return null;
  }
}

function tokenPreview(token) {
  if (!token) {
    return 'not issued';
  }
  return `${token.slice(0, 22)}...${token.slice(-10)}`;
}

function App() {
  const [selectedUser, setSelectedUser] = useState(demoUsers[0]);
  const [tokenState, setTokenState] = useState(loadTokenState);
  const [jwtProfile, setJwtProfile] = useState(null);
  const [browserProfile, setBrowserProfile] = useState(null);
  const [checks, setChecks] = useState([]);
  const [events, setEvents] = useState([]);
  const [busy, setBusy] = useState(false);

  const decodedJwt = useMemo(() => decodeJwt(tokenState.accessToken), [tokenState.accessToken]);

  useEffect(() => {
    saveTokenState(tokenState);
  }, [tokenState]);

  function log(title, detail, type = 'info') {
    setEvents((current) => [{ title, detail, type, at: new Date().toLocaleTimeString() }, ...current].slice(0, 8));
  }

  async function run(label, action) {
    setBusy(true);
    try {
      const result = await action();
      log(label, 'OK', 'success');
      return result;
    } catch (error) {
      log(label, `${error.status ?? 'ERR'} ${error.message ?? error}`, 'error');
      return null;
    } finally {
      setBusy(false);
    }
  }

  async function loginJwt(user = selectedUser) {
    const result = await run(`JWT login: ${user.userName}`, () =>
      apiRequest('/api/auth/login', {
        method: 'POST',
        body: { userName: user.userName, password: user.password },
      }),
    );
    if (result?.data) {
      setTokenState(result.data);
      setJwtProfile(null);
    }
  }

  async function refreshAccessToken() {
    const result = await run('Refresh access token', () =>
      apiRequest('/api/auth/refresh', {
        method: 'POST',
        body: { refreshToken: tokenState.refreshToken },
      }),
    );
    if (result?.data) {
      setTokenState((current) => ({
        ...current,
        accessToken: result.data.accessToken,
        expiresAt: result.data.expiresAt,
        tokenType: result.data.tokenType,
      }));
    }
  }

  async function revokeRefreshToken() {
    await run('Revoke refresh token', () =>
      apiRequest('/api/auth/refresh/revoke', {
        method: 'POST',
        body: { refreshToken: tokenState.refreshToken },
      }),
    );
  }

  async function loadJwtProfile() {
    const result = await run('Load JWT profile', () =>
      apiRequest('/api/jwt/profile', { token: tokenState.accessToken, credentials: 'omit' }),
    );
    if (result?.data) {
      setJwtProfile(result.data);
    }
  }

  async function loginCookie() {
    await run(`Cookie login: ${selectedUser.userName}`, () =>
      apiRequest('/api/cookie/login', {
        method: 'POST',
        body: { userName: selectedUser.userName, password: selectedUser.password },
      }),
    );
    await loadBrowserProfile('/api/cookie/profile', 'Load cookie profile');
  }

  async function logoutCookie() {
    await run('Cookie logout', () => apiRequest('/api/cookie/logout', { method: 'POST' }));
    setBrowserProfile(null);
  }

  async function loadBrowserProfile(path = '/api/cookie/profile', label = 'Load browser profile') {
    const result = await run(label, () => apiRequest(path));
    if (result?.data) {
      setBrowserProfile(result.data);
    }
  }

  function loginGitHub() {
    const returnUrl = encodeURIComponent(window.location.origin);
    window.location.href = `${API_BASE_URL}/api/external/github/login?returnUrl=${returnUrl}`;
  }

  async function runCheck(name, path, options = {}) {
    const startedAt = new Date().toLocaleTimeString();
    try {
      const result = await apiRequest(path, {
        method: options.method,
        token: options.tokenMode === 'jwt' ? tokenState.accessToken : undefined,
        credentials: options.tokenMode === 'jwt' ? 'omit' : 'include',
      });
      setChecks((current) => [{ name, status: result.status, ok: true, at: startedAt }, ...current].slice(0, 8));
    } catch (error) {
      setChecks((current) => [{ name, status: error.status ?? 'ERR', ok: false, at: startedAt }, ...current].slice(0, 8));
    }
  }

  return (
    <main className="appShell">
      <header className="topBar">
        <div>
          <p className="eyebrow">ASP.NET Core authentication demo</p>
          <h1>AuthDemo UI</h1>
        </div>
        <div className="apiBox">
          <span>API</span>
          <strong>{API_BASE_URL}</strong>
        </div>
      </header>

      <section className="userStrip">
        <div>
          <h2>Demo user</h2>
          <p>Выберите пользователя и проверьте разницу между authentication и authorization.</p>
        </div>
        <div className="segmented">
          {demoUsers.map((user) => (
            <button
              key={user.userName}
              className={selectedUser.userName === user.userName ? 'active' : ''}
              onClick={() => setSelectedUser(user)}
              type="button"
            >
              <strong>{user.userName}</strong>
              <span>{user.hint}</span>
            </button>
          ))}
        </div>
      </section>

      <section className="grid three">
        <Panel title="JWT login" subtitle="Access token + refresh token для API-клиентов.">
          <button className="primary" disabled={busy} onClick={() => loginJwt()} type="button">
            Login with JWT
          </button>
          <button disabled={busy || !tokenState.accessToken} onClick={loadJwtProfile} type="button">
            Load JWT profile
          </button>
          <button
            disabled={busy || !tokenState.accessToken}
            onClick={() => setTokenState((current) => ({ ...current, accessToken: '', expiresAt: '' }))}
            type="button"
          >
            Clear access token locally
          </button>
        </Panel>

        <Panel title="Cookie login" subtitle="Browser-style auth через HttpOnly cookie.">
          <button className="primary" disabled={busy} onClick={loginCookie} type="button">
            Login with cookie
          </button>
          <button disabled={busy} onClick={() => loadBrowserProfile('/api/cookie/profile', 'Load cookie profile')} type="button">
            Load cookie profile
          </button>
          <button disabled={busy} onClick={logoutCookie} type="button">
            Logout cookie
          </button>
        </Panel>

        <Panel title="GitHub login" subtitle="Внешний OAuth provider, затем локальная cookie.">
          <button className="primary" disabled={busy} onClick={loginGitHub} type="button">
            Login with GitHub
          </button>
          <button disabled={busy} onClick={() => loadBrowserProfile('/api/external/github/profile', 'Load GitHub profile')} type="button">
            Load GitHub profile
          </button>
          <button disabled={busy} onClick={() => apiRequest('/api/external/github/logout', { method: 'POST' }).then(() => setBrowserProfile(null))} type="button">
            Logout GitHub session
          </button>
        </Panel>
      </section>

      <section className="grid two">
        <Panel title="Access / Refresh token lab" subtitle="Показывает, что refresh token не является access token для API.">
          <dl className="tokenList">
            <div>
              <dt>Access token</dt>
              <dd>{tokenPreview(tokenState.accessToken)}</dd>
            </div>
            <div>
              <dt>Access expires</dt>
              <dd>{tokenState.expiresAt || 'not issued'}</dd>
            </div>
            <div>
              <dt>Refresh token</dt>
              <dd>{tokenPreview(tokenState.refreshToken)}</dd>
            </div>
            <div>
              <dt>Refresh expires</dt>
              <dd>{tokenState.refreshTokenExpiresAt || 'not issued'}</dd>
            </div>
          </dl>
          <div className="buttonRow">
            <button disabled={busy || !tokenState.refreshToken} onClick={refreshAccessToken} type="button">
              Refresh access token
            </button>
            <button disabled={busy || !tokenState.refreshToken} onClick={revokeRefreshToken} type="button">
              Revoke refresh token
            </button>
            <button
              disabled={busy || !tokenState.refreshToken}
              onClick={() => setTokenState((current) => ({ ...current, accessToken: current.refreshToken }))}
              type="button"
            >
              Misuse refresh as access
            </button>
          </div>
          {decodedJwt && <JsonBlock title="Decoded JWT payload" value={decodedJwt} />}
        </Panel>

        <Panel title="Authorized user" subtitle="Информация из HttpContext.User.">
          <div className="profileSplit">
            <Profile title="JWT user" profile={jwtProfile} />
            <Profile title="Cookie / GitHub user" profile={browserProfile} />
          </div>
        </Panel>
      </section>

      <section className="grid two">
        <Panel title="Admin and authorization checks" subtitle="Ожидаемые статусы зависят от роли и permission выбранного токена.">
          <div className="checkGrid">
            <button disabled={busy || !tokenState.accessToken} onClick={() => runCheck('JWT admin-only', '/api/jwt/admin', { tokenMode: 'jwt' })} type="button">
              JWT admin-only
            </button>
            <button disabled={busy || !tokenState.accessToken} onClick={() => runCheck('JWT reports.read', '/api/jwt/reports', { tokenMode: 'jwt' })} type="button">
              JWT reports.read
            </button>
            <button disabled={busy || !tokenState.accessToken} onClick={() => runCheck('JWT users.delete', '/api/jwt/users/demo-user', { method: 'DELETE', tokenMode: 'jwt' })} type="button">
              JWT users.delete
            </button>
            <button disabled={busy} onClick={() => runCheck('GitHub provider-only', '/api/external/github/provider-only')} type="button">
              GitHub provider-only
            </button>
          </div>
          <ResultList items={checks} />
        </Panel>

        <Panel title="Request log" subtitle="Последние успешные и ошибочные действия UI.">
          <ResultList items={events.map((event) => ({ ...event, name: event.title, status: event.detail, ok: event.type === 'success' }))} />
        </Panel>
      </section>
    </main>
  );
}

function Panel({ title, subtitle, children }) {
  return (
    <section className="panel">
      <div className="panelHeader">
        <h2>{title}</h2>
        <p>{subtitle}</p>
      </div>
      {children}
    </section>
  );
}

function Profile({ title, profile }) {
  return (
    <div className="profileBox">
      <h3>{title}</h3>
      {!profile ? (
        <p className="muted">No profile loaded.</p>
      ) : (
        <>
          <dl className="compactList">
            <div>
              <dt>Name</dt>
              <dd>{profile.userName}</dd>
            </div>
            <div>
              <dt>Scheme</dt>
              <dd>{profile.authenticationType}</dd>
            </div>
            <div>
              <dt>Roles</dt>
              <dd>{profile.roles?.length ? profile.roles.join(', ') : 'none'}</dd>
            </div>
          </dl>
          <JsonBlock title="Claims" value={profile.claims} />
        </>
      )}
    </div>
  );
}

function JsonBlock({ title, value }) {
  return (
    <details className="jsonBlock">
      <summary>{title}</summary>
      <pre>{JSON.stringify(value, null, 2)}</pre>
    </details>
  );
}

function ResultList({ items }) {
  if (!items.length) {
    return <p className="muted">No requests yet.</p>;
  }

  return (
    <ul className="resultList">
      {items.map((item, index) => (
        <li key={`${item.name}-${item.at}-${index}`} className={item.ok ? 'ok' : 'fail'}>
          <span>{item.name}</span>
          <strong>{item.status}</strong>
          <small>{item.at}</small>
        </li>
      ))}
    </ul>
  );
}

createRoot(document.getElementById('root')).render(<App />);
