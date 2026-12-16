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
- [ ] `GetEventCatalogQuery` + Validator + Handler (`IEventReadRepository.GetCatalogAsync`)
- [ ] `GetEventDetailsQuery` + Handler (`IEventReadRepository.GetDetailsByIdAsync`)
- [ ] Подключить реальные эндпоинты `/api/v1/events/*` в `Sporim.Api`

### 2.3 Predictions (`Features/Predictions`)
- [ ] `CreatePredictionCommand` + Validator + Handler (идемпотентность `Idempotency-Key`, `PredictionPlacementService`, `IShortCodeGenerator`, транзакция)
- [ ] `CancelPredictionCommand` + Validator + Handler (`PredictionCancellationService`, возврат средств, транзакция)
- [ ] `GetMyPredictionsQuery` + Handler (`IPredictionReadRepository.ListByUserAsync`)
- [ ] Подключить реальные эндпоинты `/api/v1/events/{eventId}/predictions`, `/api/v1/predictions/{predictionId}/cancel`, `/api/v1/predictions/my`

### 2.4 Proofs (`Features/Proofs`)
- [ ] `GetPublicProofQuery` + Handler (`IProofReadRepository.GetByShortCodeAsync`)
- [ ] Подключить реальный эндпоинт `/api/v1/proofs/{shortCode}`

### 2.5 Profile & Wallet (`Features/ProfileWallet`)
- [ ] Расширить `UserProfileReadModel` / `UserProfileReadRepository` и контракты `/me` полями `email` и `notificationsEnabled` (по `ACCOUNT_PROFILE.md`)
- [ ] `GetMyProfileQuery` + Handler
- [ ] `UpdateMyProfileCommand` + Validator + Handler (`PATCH /api/v1/me` — валидация `displayName`, `email`, `notificationsEnabled`)
- [ ] `GetMyWalletQuery` + Handler
- [ ] `GetPublicUserProfileQuery` + Handler
- [ ] `GetLeaderboardQuery` + Handler
- [ ] Подключить реальные эндпоинты `/api/v1/me`, `/api/v1/wallet`, `/api/v1/users/{username}`, `/api/v1/leaderboard`

### 2.6 Admin & Moderation (`Features/Moderation`)
- [ ] `GetAdminEventsQuery` + Handler (`IEventReadRepository.ListForModerationAsync`)
- [ ] `CreateDraftEventCommand` + Validator + Handler (+ `AuditLog`)
- [ ] `UpdateDraftEventCommand` + Validator + Handler (`EventModerationService`, + `AuditLog`)
- [ ] `DeleteDraftEventCommand` + Handler
- [ ] `ResolveEventCommand` + Validator + Handler (`EventResolutionService`, `EventSettlementService`, обновление `Wallet`, `UserStats`, `IRankPolicy`, `AuditLog`)
- [ ] Подключить реальные эндпоинты `/api/v1/admin/events/*`

## Этап 3. Фоновые процессы, Outbox и сидирование

- [ ] Outbox Worker (`BackgroundService`) для `IOutboxMessageRepository` и диспетчеризации `IDomainEventHandler<>`
- [ ] BackgroundService автозакрытия приёма прогнозов (`Open` → `AwaitingResult` по `AcceptUntil`)
- [ ] Dev Database Seeder (применение миграций и демо-данные по флагу конфигурации)

## Этап 4. Финализация Sporim.Api

- [ ] Удалить `MockStore`, `MockTokenService`, `MockApiEndpoints` и `State/*` после переноса всех эндпоинтов
- [ ] Добавить проверку подключения к PostgreSQL в `/health`
- [ ] Проверить полное соответствие `shared/openapi.yml` и работы фронтенда

## Этап 5. Тестирование

- [x] Создать проект `Sporim.Application.Tests` и добавить в `backend/Project.slnx`
- [x] Написать юнит-тесты для Auth (хендлеры, валидаторы, JWT, OTP)
- [x] Настроить инфраструктуру интеграционных тестов с Testcontainers (PostgreSQL) в `Sporim.Api.Tests` и покрыть Auth-эндпоинты
- [ ] Написать юнит- и интеграционные тесты для остальных фич (Events, Predictions, Proofs, ProfileWallet, Moderation)
