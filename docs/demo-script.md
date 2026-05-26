# Demo script: Authentication и Authorization в ASP.NET Core

## 1. Запуск

Быстрый запуск всего проекта:

```powershell
docker compose up --build
```

Открыть:

- React UI: `http://localhost:5173`
- Swagger: `http://localhost:5007/swagger`

Если GitHub OAuth нужен в demo, заранее создать `.env`:

```env
GITHUB_CLIENT_ID=your-client-id
GITHUB_CLIENT_SECRET=your-client-secret
```

GitHub OAuth App должен иметь callback `http://localhost:5007/signin-github`.

Локальный запуск без Docker:

```powershell
dotnet run --project src/AuthDemo.Api
cd src/AuthDemo.Ui
npm run dev
```

## 1.1. Быстрая проверка перед уроком

1. Открыть `http://localhost:5173`.
2. Открыть `http://localhost:5007/swagger`.
3. В UI выбрать `admin`, нажать **Login with JWT**.
4. Нажать **JWT admin-only** и убедиться, что результат `200`.
5. Выбрать `user`, нажать **Login with JWT**.
6. Нажать **JWT admin-only** и убедиться, что результат `403`.
7. Нажать **Login with cookie**, затем **Load cookie profile**.
8. Если настроен GitHub, нажать **Login with GitHub** и проверить возврат в UI.

## 2. Вступление

Тезис урока: `login + JWT + [Authorize]` недостаточно для production. Нужно понимать, кто аутентифицировал пользователя, как ASP.NET Core выбирает authentication scheme, какие claims попали в `HttpContext.User`, и где заканчивается authentication и начинается authorization.

- Identification: пользователь заявил "я admin".
- Authentication: система доказала, что это действительно admin.
- Authorization: система решила, что admin может сделать конкретное действие.

## 3. Public и protected endpoint

1. Открыть `GET /api/public`.
2. Показать, что token не нужен.
3. Открыть `GET /api/profile` без token.
4. Получить `401 Unauthorized`.

## 4. JWT login

1. В UI выбрать `admin`.
2. Нажать **Login with JWT**.
3. Показать `accessToken`, `refreshToken`, decoded JWT payload.
4. Нажать **Load JWT profile**.
5. Показать claims `sub`, `name`, `role`, `permission`.

Важно: plain-text passwords и локальная генерация JWT здесь только для обучения.

## 5. Access token и Refresh token

1. Нажать **Clear access token locally**.
2. Показать, что access token исчез на клиенте.
3. Нажать **Refresh access token**.
4. Показать новый access token.
5. Нажать **Misuse refresh as access**.
6. Выполнить admin check и получить `401`.
7. Нажать **Revoke refresh token**.
8. Повторить refresh и получить `401`.

Главный тезис: refresh token не является access token для API.

## 6. Roles

1. Войти как `admin/admin`.
2. Проверить `JWT admin-only`: 200.
3. Войти как `user/user`.
4. Проверить `JWT admin-only`: 403.

Роли удобны для простых правил, но плохо масштабируются для сложной бизнес-логики.

## 7. Policies и permissions

1. Войти как `manager/manager`.
2. Проверить `JWT reports.read`: 200.
3. Проверить `JWT users.delete`: 403.
4. Войти как `admin/admin`.
5. Повторить `JWT users.delete`: 200.

`CanReadReports` и `CanDeleteUsers` проверяют claim `permission`, а не роль.

## 8. Resource-based authorization

Сценарий заказов:

- `order-1` принадлежит `user`;
- `order-2` принадлежит `manager`;
- `order-3` принадлежит `admin`;
- `Admin` читает любой заказ.

Показать через Swagger или `http/auth-demo.http`:

- `user/user` читает `order-1`: 200.
- `user/user` читает `order-2`: 403.
- `admin/admin` читает `order-2`: 200.

## 9. Cookies

1. В UI выбрать пользователя.
2. Нажать **Login with cookie**.
3. Показать профиль из `HttpContext.User`.
4. Объяснить `HttpOnly`, `Secure`, `SameSite`.
5. Нажать **Logout cookie**.

## 10. Несколько authentication schemes

Показать `/api/multi-scheme/me`.

- `DefaultAuthenticateScheme` строит `HttpContext.User` по умолчанию.
- `DefaultChallengeScheme` отвечает за challenge при 401.
- Явное `AuthenticationSchemes = "Bearer,Cookies"` позволяет endpoint принять несколько механизмов.
- GitHub в demo является challenge scheme, а не scheme для каждого API-запроса после login.

## 11. Внешний провайдер: GitHub OAuth

Перед demo создать GitHub OAuth App:

- Homepage URL: `http://localhost:5007`.
- Callback URL: `http://localhost:5007/signin-github`.
- Client ID/Secret положить в user-secrets или `.env` для Docker Compose.

Демо:

1. В UI нажать **Login with GitHub**.
2. GitHub показывает consent/login.
3. GitHub возвращает пользователя на `/signin-github`.
4. ASP.NET Core получает GitHub access token и вызывает `https://api.github.com/user`.
5. API создает локальную cookie и возвращает браузер в UI.
6. Показать claims `github_user_id`, `name`, `identity_provider=GitHub`.
7. Проверить `GitHub provider-only`.

Главный акцент: внешний провайдер отвечает за вход пользователя, но бизнес-авторизация остается ответственностью API.

## 12. Production-ошибки

- Отключили HTTPS.
- Валидируют signature, но не проверяют audience.
- Используют `id_token` как access token.
- Держат access token в `localStorage` без XSS-модели.
- Делают authorization только на frontend.
- Завязали все на роль `Admin`.
- Не различают 401 и 403.
- Не логируют security-события.
- Хранят OAuth client secret в репозитории или Docker image.
- Не делают account linking для external login.

## 13. Резервный план, если GitHub недоступен

Если нет интернета, GitHub недоступен или OAuth App не настроен:

1. Пропустить live-login через GitHub.
2. Показать код `AddOAuth(AuthConstants.Schemes.GitHub, ...)` в `Program.cs`.
3. Показать endpoint `/api/external/github/login`.
4. Объяснить flow: challenge -> GitHub -> callback `/signin-github` -> локальная cookie.
5. Подчеркнуть, что локальные JWT/cookie/authorization сценарии не зависят от GitHub.
