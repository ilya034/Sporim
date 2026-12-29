# СПОРИМ

Платформа социальных прогнозов: выбор события, фиксация прогноза и игровых баллов до дедлайна, отслеживание исходов и истории прогнозов.

## Структура репозитория

- `backend/` — ASP.NET Core Web API на .NET 10 (`Sporim.Domain`, `Sporim.Application`, `Sporim.Infrastructure`, `Sporim.Api`) с PostgreSQL, EF Core, JWT-авторизацией и тестами (`tests/`).
- `frontend/` — веб-клиент на React, TypeScript и Vite.
- `shared/openapi.yml` — единый OpenAPI-контракт API.
- `docker-compose.yml` — конфигурация для запуска всего стека (`postgres`, `backend`, `frontend`).
- `docs/` — материалы по аналитике и проектированию.

---

## Быстрый запуск через Docker Compose (рекомендуемый)

Требования: **Docker** и **Docker Compose**.

Из корня репозитория:

```bash
docker compose up --build
```

Для запуска в фоновом режиме:

```bash
docker compose up --build -d
```

Остановка контейнеров:

```bash
docker compose down
```

Остановка с полной очисткой базы данных (volume `sporim_pg_data`):

```bash
docker compose down -v
```

### Доступные сервисы после запуска

| Сервис | Адрес |
| --- | --- |
| Frontend | `http://localhost:5173` |
| Backend API (базовый URL) | `http://localhost:5000/api/v1` |
| Интерактивная документация API (Scalar) | `http://localhost:5000/docs` |
| Панель модератора | `http://localhost:5000/admin` |
| OpenAPI-спецификация | `http://localhost:5000/openapi/v1.json` |
| Healthcheck (включая проверку PostgreSQL) | `http://localhost:5000/health` |
| PostgreSQL | `localhost:5432` (БД/логин/пароль по умолчанию: `sporim`) |

При старте в режиме `Development` с `Seeding__Enabled=true` бэкенд автоматически применяет миграции EF Core и заполняет базу начальными пользователями и событиями.

---

## Локальный запуск для разработки (без полной сборки в Docker)

### Требования

- **.NET 10 SDK**
- **Node.js >= 20.19.0** и **npm**
- **PostgreSQL 16** (локально или в Docker)

### 1. Запуск PostgreSQL

Проще всего поднять только контейнер с базой данных:

```bash
docker compose up -d postgres
```

### 2. Запуск Backend (.NET 10)

Бэкенд требует строку подключения к PostgreSQL (`ConnectionStrings__DefaultConnection`). В режиме `Development` автоматически подхватываются dev-настройки из `backend/src/Sporim.Api/appsettings.Development.json` (ключ подписи JWT, фиксированный OTP-код `482910` и автосидирование БД).

```bash
cd backend
dotnet restore Project.slnx
ConnectionStrings__DefaultConnection="Host=localhost;Port=5432;Database=sporim;Username=sporim;Password=sporim" \
  dotnet run --project src/Sporim.Api
```

> В PowerShell (Windows):
> ```powershell
> cd backend
> dotnet restore Project.slnx
> $env:ConnectionStrings__DefaultConnection="Host=localhost;Port=5432;Database=sporim;Username=sporim;Password=sporim"
> dotnet run --project src/Sporim.Api
> ```

Сервер запустится на `http://localhost:5000`.

### 3. Запуск Frontend (Vite)

```bash
cd frontend
npm install
```

Создайте файл `frontend/.env.local` (можно скопировать из `frontend/.env.example`):

- Для работы с локальным бэкендом:
  ```env
  VITE_API_BASE_URL=http://localhost:5000
  VITE_USE_MOCK_API=false
  ```
- Для автономного деморежима без бэкенда (локальные демонстрационные события и кошелёк):
  ```env
  VITE_API_BASE_URL=http://localhost:5000
  VITE_USE_MOCK_API=true
  ```

Запуск dev-сервера:

```bash
npm run dev
```

Приложение откроется на `http://localhost:5173`.

Проверка production-сборки фронтенда:

```bash
npm run build
npm run preview
```

---

## Переменные окружения

### Docker Compose / Backend

| Переменная | Назначение | Значение по умолчанию (dev) |
| --- | --- | --- |
| `POSTGRES_USER` | Пользователь PostgreSQL | `sporim` |
| `POSTGRES_PASSWORD` | Пароль PostgreSQL | `sporim` |
| `POSTGRES_DB` | Имя базы данных | `sporim` |
| `ConnectionStrings__DefaultConnection` | Строка подключения EF Core к PostgreSQL | Задаётся в `docker-compose.yml` |
| `Jwt__SigningKey` (`JWT_SIGNING_KEY`) | Секретный ключ подписи JWT (обязателен в `Production`, >= 32 байт) | Dev-ключ из `appsettings.Development.json` |
| `EmailOtp__DevFixedCode` (`EMAIL_OTP_DEV_FIXED_CODE`) | Фиксированный код подтверждения почты в dev-режиме | `482910` |
| `Database__ApplyMigrationsOnStartup` | Автоматическое применение миграций EF Core при старте (в т.ч. в `Production`) | `false` (`true` в dev/Docker) |
| `Seeding__Enabled` | Заполнение БД демо-данными при старте (только в `Development`) | `true` |
| `BackgroundJobs__Enabled` | Включение фоновых воркеров (`OutboxProcessorWorker`, `EventAcceptanceClosingWorker`) | `true` |
| `Cors__AllowedOrigins` | Разрешённые origin'ы для CORS в `Production` (массив или строка через запятую) | Пусто (`*` только в `Development`) |
| `RateLimiting__Enabled` | Базовый Rate Limiting на `/api/v1/auth/*` и `POST /api/v1/events/{id}/predictions` | `true` |
| `BootstrapAdmin__Enabled` | Идемпотентное создание начального администратора при старте (`BootstrapAdmin__Email`, `BootstrapAdmin__Username`, `BootstrapAdmin__DisplayName`) | `false` |

### Frontend

| Переменная | Назначение | По умолчанию |
| --- | --- | --- |
| `VITE_API_BASE_URL` | Адрес backend API | `http://localhost:5000` |
| `VITE_USE_MOCK_API` | `true` — встроенные демо-данные, `false` — запросы к API | `true` в `.env.example`, `false` в Docker |

---

## Тестовые пользователи и авторизация (Dev)

При первом запуске `DevDatabaseSeeder` создаёт трёх пользователей в PostgreSQL (у каждого начислен стартовый бонус):

| Email | Username / Telegram ID | Роль |
| --- | --- | --- |
| `vanya@sporim.ru` | `vanya_analyst` | `user` |
| `moderator@sporim.ru` | `moderator_max` | `moderator` |
| `admin@sporim.ru` | `admin_root` | `admin` |

### Получение JWT через Email OTP

1. Запросить код:
   ```bash
   curl -X POST http://localhost:5000/api/v1/auth/email/request-code \
     -H "Content-Type: application/json" \
     -d '{"email":"vanya@sporim.ru"}'
   ```
2. Подтвердить код (`482910` в dev-режиме) и получить `accessToken`:
   ```bash
   curl -X POST http://localhost:5000/api/v1/auth/email/verify-code \
     -H "Content-Type: application/json" \
     -d '{"email":"vanya@sporim.ru","code":"482910"}'
   ```
3. Передавать полученный токен в заголовке `Authorization: Bearer <accessToken>`.

### Вход через OAuth в dev-режиме

`POST /api/v1/auth/oauth/telegram` или `POST /api/v1/auth/oauth/vk` принимают любой непустой `externalAuthToken` (кроме `invalid` и `invalid-token`), например:

```bash
curl -X POST http://localhost:5000/api/v1/auth/oauth/telegram \
  -H "Content-Type: application/json" \
  -d '{"externalAuthToken":"vanya_analyst"}'
```

### Отладочные инструменты (только в `Development`)

Все маршруты API (`auth`, `events`, `predictions`, `proofs`, `me`, `wallet`, `users`, `leaderboard`, `admin/events`, `health`) работают поверх PostgreSQL.

- Заголовок `X-Mock-Delay: 800` (только в окружении `Development`) — добавить искусственную задержку ответа в миллисекундах (до `5000` мс) для проверки состояний загрузки на клиенте.

---

## Запуск тестов

### Backend

```bash
cd backend
dotnet test Project.slnx
```

> Интеграционные тесты (`Sporim.Infrastructure.Tests`, `Sporim.Api.Tests`) используют Testcontainers — для их прохождения должен быть запущен Docker.

### Frontend

```bash
cd frontend
npm test
```

---

## Развёртывание на тестовом стенде (Docker Compose + GHCR + Nginx)

Образы `backend` и `frontend` собираются автоматически в GitHub Actions ([`.github/workflows/docker-publish.yml`](.github/workflows/docker-publish.yml)) при пуше в `master` (или вручную через `workflow_dispatch`) и публикуются в GitHub Container Registry:

- `ghcr.io/<owner>/sporim/backend:<tag>`
- `ghcr.io/<owner>/sporim/frontend:<tag>`

Образ `frontend` собирается с `VITE_API_BASE_URL=""`, а встроенный Nginx проксирует `/api/`, `/admin/`, `/docs`, `/openapi/` и `/health` на контейнер `backend:5000`. Внешний TLS/HTTPS обслуживается существующим контейнером `nginx` + `certbot` через общую сеть (`PROXY_NETWORK=services_vps_net`).

### Шаги на сервере

1. Создайте A-запись для домена (например, `sporim.soon.it`) на IP сервера.
2. Подготовьте рабочий каталог на сервере (например, `/opt/sporim`), скопируйте `docker-compose.deploy.yml` и создайте `.env` из `deploy/.env.example`:
   ```bash
   cp deploy/.env.example .env
   openssl rand -base64 48 # используйте для JWT_SIGNING_KEY и POSTGRES_PASSWORD
   ```
3. Если пакеты в GHCR приватные, выполните вход (с PAT-токеном с правом `read:packages`):
   ```bash
   echo "<GITHUB_PAT>" | docker login ghcr.io -u <GITHUB_USER> --password-stdin
   ```
4. Выпустите сертификат Let's Encrypt через существующий `certbot`, добавьте SNI-маршрут в `nginx.conf` и конфиг по шаблону [`deploy/nginx-sporim.conf`](deploy/nginx-sporim.conf), затем перезагрузите `nginx`.
5. Поднимите стенд:
   ```bash
   docker compose -f docker-compose.deploy.yml pull
   docker compose -f docker-compose.deploy.yml up -d
   ```
6. Обновление стенда после новой сборки в GHCR:
   ```bash
   docker compose -f docker-compose.deploy.yml pull && docker compose -f docker-compose.deploy.yml up -d
   ```

После запуска будут доступны:
- `https://<DOMAIN>/` — веб-клиент «СПОРИМ»
- `https://<DOMAIN>/admin/` — встроенная панель модератора
- `https://<DOMAIN>/docs` — OpenAPI / Scalar документация
- `https://<DOMAIN>/health` — healthcheck бэкенда и PostgreSQL
