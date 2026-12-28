# План реализации Backend: Application и API

Статусы:
- `[ ]` — не начато
- `[~]` — в работе
- `[x]` — выполнено

Принятые решения:
- **OAuth и Email OTP**: dev-реализация (демо-провайдеры Telegram/VK + in-memory коды с логированием и cooldown), но полноценный подписанный JWT.
- **Профиль**: учитываем [ACCOUNT_PROFILE.md](ACCOUNT_PROFILE.md) (`PATCH /api/v1/me`, поля `email` и `notificationsEnabled` в `/me`).
- **Интеграционные тесты API**: полноценные тесты с `WebApplicationFactory` и Testcontainers (PostgreSQL).

---

## Этап 1. Базовая инфраструктура Application и Auth

- [x] Провести аудит `Sporim.Domain`, `Sporim.Infrastructure`, `Sporim.Application` и `Sporim.Api`
- [x] Реализовать регистрацию `ICommandHandler<,>`, `IQueryHandler<,>`, `IDomainEventHandler<>` в `Sporim.Application/DependencyInjection.cs`
- [x] Реализовать `JwtOptions` и `JwtAuthTokenService : IAuthTokenService` в `Sporim.Infrastructure`
- [x] Реализовать dev-валидатор `DevExternalAuthValidator : IExternalAuthValidator` (Telegram / VK)
- [x] Реализовать `IEmailOtpService` + `InMemoryEmailOtpService` (TTL, cooldown, логирование кода в dev)
- [x] Реализовать `HttpCurrentUserContext : ICurrentUserContext` в `Sporim.Api`
- [x] Настроить JWT Bearer Authentication, Authorization policies (`ModeratorOrAdmin`) и маппер `Result<T>` / `DomainError` → `ApiError` в `Sporim.Api`

## Этап 2. Слой Application — Features (Commands, Queries, Validators)

### 2.1 Auth (`Features/Auth`)
- [x] `OAuthLoginCommand` + `OAuthLoginCommandValidator` + `OAuthLoginCommandHandler` (поиск/создание `User` + `Wallet` с welcome bonus + `UserStats` в `IUnitOfWork`, выдача JWT)
- [x] `RequestEmailCodeCommand` + `RequestEmailCodeCommandValidator` + `RequestEmailCodeCommandHandler`
- [x] `VerifyEmailCodeCommand` + `VerifyEmailCodeCommandValidator` + `VerifyEmailCodeCommandHandler`
- [x] Подключить реальные эндпоинты `/api/v1/auth/*` в `Sporim.Api`

### 2.2 Events (`Features/Events`)
- [x] `GetEventCatalogQuery` + Validator + Handler (`IEventReadRepository.GetCatalogAsync`)
- [x] `GetEventDetailsQuery` + Handler (`IEventReadRepository.GetDetailsByIdAsync`)
- [x] Подключить реальные эндпоинты `/api/v1/events/*` в `Sporim.Api`

### 2.3 Predictions (`Features/Predictions`)
- [x] `CreatePredictionCommand` + Validator + Handler (идемпотентность `Idempotency-Key`, `PredictionPlacementService`, `IShortCodeGenerator`, транзакция, обновление `UserStats`)
- [x] `CancelPredictionCommand` + Handler (`PredictionCancellationService`, возврат средств, транзакция)
- [x] `GetMyPredictionsQuery` + Validator + Handler (`IPredictionReadRepository.ListByUserAsync`)
- [x] Подключить реальные эндпоинты `/api/v1/events/{eventId}/predictions`, `/api/v1/predictions/{predictionId}/cancel`, `/api/v1/predictions/my`

### 2.4 Proofs (`Features/Proofs`)
- [x] `GetPublicProofQuery` + Handler (`IProofReadRepository.GetByShortCodeAsync` + `IDateTimeProvider`)
- [x] Подключить реальный эндпоинт `GET /api/v1/proofs/{shortCode}` (`ProofsEndpoints.cs` + маппинг `PublicProofReadModel` → `PublicProofDto`)

### 2.5 Profile & Wallet (`Features/ProfileWallet`)
- [x] Расширить `UserProfileReadModel`, `UserProfileReadRepository` и `UserProfileDto` полями `email` и `notificationsEnabled` для `/me` (по `ACCOUNT_PROFILE.md`, без утечки этих полей в публичном `/users/{username}`)
- [x] `GetMyProfileQuery` + Handler
- [x] `UpdateMyProfileCommand` + Validator + Handler (`PATCH /api/v1/me` — валидация `displayName`, `email` с проверкой уникальности, `notificationsEnabled`, проверка инварианта `User.UpdateProfile`)
- [x] `GetMyWalletQuery` + Handler
- [x] `GetPublicUserProfileQuery` + Handler (`GET /api/v1/users/{username}`, поддержка `portfolioMode`)
- [x] `GetLeaderboardQuery` + Validator + Handler (`GET /api/v1/leaderboard`, опциональный фильтр `category` и `limit`)
- [x] Подключить реальные эндпоинты `GET /api/v1/me`, `GET /api/v1/wallet`
- [x] Подключить реальные эндпоинты `PATCH /api/v1/me`, `GET /api/v1/users/{username}`, `GET /api/v1/leaderboard`

### 2.6 Admin & Moderation (`Features/Moderation`)
- [x] `GetAdminEventsQuery` + Handler (`IEventReadRepository.ListForModerationAsync`)
- [x] `CreateDraftEventCommand` + Validator + Handler (+ `AuditLog`)
- [x] `UpdateDraftEventCommand` + Validator + Handler (`EventModerationService`, + `AuditLog`)
- [x] `DeleteDraftEventCommand` + Handler
- [x] `ResolveEventCommand` + Validator + Handler (`EventResolutionService`, `EventSettlementService`, обновление `Wallet`, `UserStats`, `AuditLog`)
- [x] Подключить реальные эндпоинты `/api/v1/admin/events/*`
- [x] Встроенная панель модератора (`/admin`) и документация Scalar (`/docs`)

## Этап 3. Фоновые процессы, Outbox и сидирование

- [x] Доработать `OutboxSerializer` (реестр типов `IDomainEvent` и десериализация) и реализовать `OutboxProcessorWorker : BackgroundService` для `IOutboxMessageRepository` и диспетчеризации `IDomainEventHandler<>` (с лимитом попыток и логированием)
- [x] Добавить `IEventRepository.ListOpenWithExpiredDeadlineAsync(...)` и реализовать `EventAcceptanceClosingWorker : BackgroundService` для автозакрытия приёма прогнозов (`Open` → `AwaitingResult` по `AcceptUntil`)
- [x] Добавить флаг конфигурации `BackgroundJobs:Enabled` (отключаемый в интеграционных тестах)
- [x] Dev Database Seeder (применение миграций и демо-данные по флагу конфигурации)

## Этап 4. Финализация Sporim.Api и подготовка к Production

- [x] Удалить `MockStore`, `MockTokenService`, `MockApiEndpoints`, `State/*` и ограничить `X-Mock-Delay` только `Development` (или удалить)
- [x] Добавить проверку подключения к PostgreSQL (`CanConnectAsync`) в `/health` (`200` / `503`)
- [x] Усилить конфигурацию для `Production`: обязательный `Jwt:SigningKey` (>= 32 байт, без генерации эфемерного ключа), настраиваемый `Cors:AllowedOrigins`, `UseForwardedHeaders()` за reverse proxy, базовый Rate Limiting на `/auth/*` и создание прогнозов
- [x] Вынести `Database.MigrateAsync()` под отдельный флаг `Database:ApplyMigrationsOnStartup` (для применения миграций в `Production` без dev-сидера) и предусмотреть создание начального админа (`BootstrapAdmin` / скрипт)
- [x] Обновить `shared/openapi.yml` (`PATCH /api/v1/me`, поля `email` и `notificationsEnabled`) и проверить совместимость с фронтендом

## Этап 5. Тестирование и финальная проверка

- [x] Создать проект `Sporim.Application.Tests` и добавить в `backend/Project.slnx`
- [x] Написать юнит-тесты для Auth (хендлеры, валидаторы, JWT, OTP) и валидаторов Predictions
- [x] Настроить инфраструктуру интеграционных тестов с Testcontainers (PostgreSQL) в `Sporim.Api.Tests` и покрыть Auth, Events/Moderation и Predictions/Wallet
- [x] Написать юнит-тесты для `GetPublicProof`, `UpdateMyProfile`, `GetPublicUserProfile`, `GetLeaderboard` и round-trip `OutboxSerializer`
- [x] Написать интеграционные тесты (`ProofsProfileAndWorkersIntegrationTests`, `/health`, фоновые воркеры) и заменить/удалить устаревшие тесты на `MockStore` (`MockApiIntegrationTests`, `StakeCancellationTests`)
- [x] Прогнать финальную проверку CI: `dotnet format --verify-no-changes`, `dotnet build -c Release`, `dotnet test -c Release`

## Вне скоупа MVP (Этап 2 — после первого развёртывания)

- [ ] Реальные провайдеры авторизации: SMTP для Email OTP и проверка подписей Telegram/VK OAuth
- [ ] Redis (кэширование `/proofs/{shortCode}` и каталога, распределённый Rate Limiting)
- [ ] Hangfire + SkiaSharp + S3/MinIO для фоновой генерации OpenGraph-карточек
- [ ] Серверные эндпоинты для избранного (`FavoriteEvent`) и UGC-предложений (`OnModeration`)
- [ ] Отдельная роль БД `app_backend_user` (`REVOKE UPDATE, DELETE ON predictions, ledger`) и наблюдаемость (Serilog/OpenTelemetry)
