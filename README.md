# AuthDemo

Demo-приложение для открытого урока **"Аутентификация и авторизация в ASP.NET Core: от простого логина до production-aware реализации"**.

Проект показывает локальный JWT, cookie authentication, несколько authentication schemes, роли, permissions, policies, custom `AuthorizationHandler`, resource-based authorization, внешний OAuth-провайдер GitHub и небольшой React UI для демонстрации сценариев.

## Структура

```text
AuthDemo.slnx
docker-compose.yml
.env.example
src/AuthDemo.Api
src/AuthDemo.Ui
README.md
docs/demo-script.md
docs/security-checklist.md
http/auth-demo.http
```

API сделан на .NET 10 Minimal APIs. React UI сделан отдельным Vite-проектом `src/AuthDemo.Ui`.

## Быстрый запуск через Docker Compose

```powershell
docker compose up --build
```

После запуска:

```text
React UI: http://localhost:5173
Swagger:  http://localhost:5007/swagger
API:      http://localhost:5007
```

Остановка:

```powershell
docker compose down
```

Compose запускает два сервиса:

- `api` - ASP.NET Core API внутри контейнера на `8080`, наружу проброшен `localhost:5007`;
- `ui` - собранный React UI через nginx, наружу проброшен `localhost:5173`.

Для GitHub OAuth в Docker создайте `.env` рядом с `docker-compose.yml`:

```env
GITHUB_CLIENT_ID=your-client-id
GITHUB_CLIENT_SECRET=your-client-secret
```

Если GitHub secrets не заданы, все локальные JWT/cookie сценарии работают, а GitHub login покажет понятную ошибку настройки.

## Локальный запуск без Docker

API:

```powershell
dotnet run --project src/AuthDemo.Api
```

UI:

```powershell
cd src/AuthDemo.Ui
npm install
npm run dev
```

URL:

```text
React UI: http://localhost:5173
Swagger:  http://localhost:5007/swagger
```

## Demo-пользователи

| Login | Password | Role | Permissions |
| --- | --- | --- | --- |
| admin | admin | Admin | users.read, users.delete, reports.read |
| manager | manager | Manager | reports.read |
| user | user | User | profile.read |

Пароли хранятся plain text только потому, что это учебный demo. В production используйте ASP.NET Core Identity или внешний identity provider.

## Локальный JWT и Refresh Token

```http
POST http://localhost:5007/api/auth/login
Content-Type: application/json

{
  "userName": "admin",
  "password": "admin"
}
```

Ответ содержит `accessToken`, `expiresAt`, `tokenType`, `refreshToken`, `refreshTokenExpiresAt`.

JWT содержит claims `sub`, `name`, `role`, `permission`. Refresh token в этом проекте opaque и хранится в памяти API.

Получить новый access token:

```http
POST http://localhost:5007/api/auth/refresh
Content-Type: application/json

{
  "refreshToken": "<refreshToken>"
}
```

Отозвать refresh token:

```http
POST http://localhost:5007/api/auth/refresh/revoke
Content-Type: application/json

{
  "refreshToken": "<refreshToken>"
}
```

## 401 / 403 / 200

- `GET /api/profile` без token -> `401 Unauthorized`: пользователь не аутентифицирован.
- `DELETE /api/jwt/users/user-123` с token `manager/manager` -> `403 Forbidden`: пользователь известен, но нет permission `users.delete`.
- `DELETE /api/jwt/users/user-123` с token `admin/admin` -> `200 OK`: пользователь известен и permission есть.

## React UI

UI показывает:

- JWT login и decoded access token;
- cookie login/logout;
- GitHub external login;
- access token / refresh token сценарии;
- misuse refresh token as access token;
- профиль из `HttpContext.User`;
- admin/permission checks.

Для GitHub кнопка **Login with GitHub** отправляет браузер на API endpoint `/api/external/github/login?returnUrl=http://localhost:5173`. После callback API возвращает пользователя обратно в UI.

## Сценарии для демонстрации в UI

| Сценарий | Что нажать в UI | Что показать |
| --- | --- | --- |
| Public vs protected | открыть Swagger или `http/auth-demo.http` | `/api/public` возвращает `200`, `/api/profile` без token возвращает `401` |
| JWT login | выбрать `admin`, нажать **Login with JWT** | access token, refresh token, decoded JWT payload |
| Claims | нажать **Load JWT profile** | `HttpContext.User`, `sub`, `name`, `role`, `permission` |
| Refresh token | **Clear access token locally**, затем **Refresh access token** | новый access token без повторного ввода пароля |
| Ошибка refresh token | **Revoke refresh token**, затем **Refresh access token** | `401`, потому что refresh token отозван |
| Нельзя использовать refresh как access | **Misuse refresh as access**, затем admin check | `401`, потому что refresh token не является JWT access token |
| Cookie auth | **Login with cookie**, затем **Load cookie profile** | browser session через `HttpOnly` cookie |
| GitHub OAuth | **Login with GitHub** | redirect к GitHub, callback, локальная cookie в API |
| Role authorization | JWT login как `admin` и `user`, затем **JWT admin-only** | `admin` получает `200`, `user` получает `403` |
| Permission authorization | JWT login как `manager`, затем **JWT reports.read** и **JWT users.delete** | `reports.read` дает `200`, `users.delete` дает `403` |

## Таблица кейсов и endpoint'ов

| Кейс | Endpoint | Authentication | Authorization |
| --- | --- | --- | --- |
| Public endpoint | `GET /api/public` | не требуется | не требуется |
| Protected profile | `GET /api/profile` | default `Bearer` | authenticated user |
| Local JWT login | `POST /api/auth/login` | не требуется | проверка demo credentials |
| Refresh access token | `POST /api/auth/refresh` | refresh token в body | active refresh token |
| Revoke refresh token | `POST /api/auth/refresh/revoke` | refresh token в body | demo revoke |
| JWT profile | `GET /api/jwt/profile` | `Bearer` | authenticated user |
| Admin-only | `GET /api/jwt/admin` | `Bearer` | role `Admin` |
| Reports | `GET /api/jwt/reports` | `Bearer` | permission `reports.read` |
| Delete users | `DELETE /api/jwt/users/{id}` | `Bearer` | permission `users.delete` |
| Cookie login | `POST /api/cookie/login` | не требуется | проверка demo credentials |
| Cookie profile | `GET /api/cookie/profile` | `Cookies` | authenticated user |
| Multiple schemes | `GET /api/multi-scheme/me` | `Bearer` или `Cookies` | authenticated user |
| Role policy | `GET /api/roles/admin-only` | default `Bearer` | role `Admin` |
| Permission policy | `GET /api/permissions/reports/read` | default `Bearer` | permission `reports.read` |
| Resource-based authorization | `GET /api/orders/{orderId}` | default `Bearer` | owner или `Admin` |
| GitHub login | `GET /api/external/github/login` | GitHub OAuth challenge | external login |
| GitHub profile | `GET /api/external/github/profile` | `Cookies` | authenticated user |
| GitHub-only policy | `GET /api/external/github/provider-only` | `Cookies` | claim `identity_provider=GitHub` |

## GitHub OAuth setup

Создайте OAuth App:

1. GitHub -> Settings -> Developer settings -> OAuth Apps -> New OAuth App.
2. Application name: `AuthDemo`.
3. Homepage URL: `http://localhost:5007`.
4. Authorization callback URL: `http://localhost:5007/signin-github`.
5. Скопируйте Client ID и Client Secret.

Локально без Docker:

```powershell
dotnet user-secrets init --project src/AuthDemo.Api
dotnet user-secrets set "Authentication:GitHub:ClientId" "<client-id>" --project src/AuthDemo.Api
dotnet user-secrets set "Authentication:GitHub:ClientSecret" "<client-secret>" --project src/AuthDemo.Api
```

Через Docker Compose используйте `.env`, как показано выше.

GitHub OAuth в этом demo не является полноценным OIDC-сценарием. Мы используем GitHub user endpoint, получаем профиль и создаем локальную `HttpOnly` cookie. Бизнес-авторизация остается ответственностью API.

## Docker Compose troubleshooting

| Проблема | Что проверить |
| --- | --- |
| `port is already allocated` | Освободить `5007` или `5173`, либо поменять published port в `docker-compose.yml`. |
| UI открылся, но API недоступен | Проверить, что сервис `api` запущен: `docker compose ps`; открыть `http://localhost:5007/swagger`. |
| GitHub login показывает ошибку настройки | Создать `.env` с `GITHUB_CLIENT_ID` и `GITHUB_CLIENT_SECRET`, затем выполнить `docker compose up --build`. |
| GitHub callback не проходит | В GitHub OAuth App должен быть callback `http://localhost:5007/signin-github`. |
| Изменения в UI не видны | Выполнить `docker compose build ui --no-cache` или локально использовать `npm run dev`. |
| Изменения в API не видны | Выполнить `docker compose build api --no-cache`. |
| Нужно полностью пересобрать | `docker compose down` затем `docker compose up --build`. |

## Endpoints

- `GET /api/public`
- `GET /api/profile`
- `POST /api/auth/login`
- `POST /api/auth/refresh`
- `POST /api/auth/refresh/revoke`
- `GET /api/jwt/profile`
- `GET /api/jwt/admin`
- `GET /api/jwt/reports`
- `DELETE /api/jwt/users/{id}`
- `POST /api/cookie/login`
- `POST /api/cookie/logout`
- `GET /api/cookie/profile`
- `GET /api/multi-scheme/me`
- `GET /api/roles/admin-only`
- `GET /api/roles/manager-or-admin`
- `GET /api/permissions/reports/read`
- `DELETE /api/permissions/users/delete`
- `GET /api/orders/{orderId}`
- `GET /api/external/github/login`
- `GET /api/external/github/profile`
- `GET /api/external/github/provider-only`
- `POST /api/external/github/logout`

## Термины

- Authentication: проверка личности вызывающего.
- Authorization: решение, можно ли выполнить действие.
- JWT: подписанный token с claims; API должен проверять issuer, audience, signature и lifetime.
- Cookies: browser-friendly session mechanism; cookie должна быть `HttpOnly`, `Secure`, с осознанным `SameSite`.
- OAuth 2.0: framework делегированной авторизации.
- OIDC: identity layer поверх OAuth 2.0, добавляет login и `id_token`.
- Access token: token для API/resource server.
- ID token: token для клиента, подтверждает факт login; не использовать как access token.
- Refresh token: token для получения нового access token; не отправлять в API как access token.

## Production-ready checklist

См. [docs/security-checklist.md](docs/security-checklist.md).

## Demo-only места

- Plain-text passwords в `InMemoryDemoUserStore`.
- Локальная генерация JWT внутри API.
- Symmetric signing key в `appsettings.json`.
- `CookieSecurePolicy.None` для локального HTTP.
- InMemory-хранилище пользователей, заказов и refresh tokens.
- GitHub OAuth App без полноценной пользовательской базы и account linking.

Эти настройки нужны, чтобы урок был понятным и быстрым. Их нельзя переносить в production без переработки.
