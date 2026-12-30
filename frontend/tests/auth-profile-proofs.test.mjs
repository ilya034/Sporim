import { after, before, beforeEach, test } from 'node:test'
import assert from 'node:assert/strict'
import { createServer } from 'vite'

let demoServer, apiServer
let authApi, profileApi, profileDemoApi, proofsApi, proofsDemoApi, predictionsApi, formatters, mockEvents
const originalFetch = globalThis.fetch
const storageDescriptor = Object.getOwnPropertyDescriptor(globalThis, 'sessionStorage')
const windowDescriptor = Object.getOwnPropertyDescriptor(globalThis, 'window')
const store = new Map()
const dispatchedEvents = []

before(async () => {
  Object.defineProperty(globalThis, 'sessionStorage', {
    configurable: true,
    value: {
      getItem: key => store.get(key) ?? null,
      setItem: (key, value) => store.set(key, value),
      removeItem: key => store.delete(key),
    },
  })
  Object.defineProperty(globalThis, 'window', {
    configurable: true,
    value: {
      dispatchEvent: event => dispatchedEvents.push(event.type),
      setTimeout: resolve => setTimeout(resolve, 0),
    },
  })

  const baseConfig = {
    server: { middlewareMode: true, hmr: false, watch: null },
    optimizeDeps: { noDiscovery: true, include: [] },
  }
  demoServer = await createServer({
    ...baseConfig,
    define: { 'import.meta.env.VITE_USE_MOCK_API': '"true"' },
  })
  apiServer = await createServer({
    ...baseConfig,
    define: {
      'import.meta.env.VITE_USE_MOCK_API': '"false"',
      'import.meta.env.VITE_API_BASE_URL': '"http://api.test"',
    },
  })

  authApi = await apiServer.ssrLoadModule('/src/api/auth.ts')
  profileApi = await apiServer.ssrLoadModule('/src/api/profile.ts')
  profileDemoApi = await demoServer.ssrLoadModule('/src/api/profile.ts')
  proofsApi = await apiServer.ssrLoadModule('/src/api/proofs.ts')
  proofsDemoApi = await demoServer.ssrLoadModule('/src/api/proofs.ts')
  predictionsApi = await demoServer.ssrLoadModule('/src/api/predictions.ts')
  formatters = await apiServer.ssrLoadModule('/src/utils/formatters.ts')
  mockEvents = (await demoServer.ssrLoadModule('/src/data/mockEvents.ts')).mockEvents
})

beforeEach(() => {
  store.clear()
  dispatchedEvents.length = 0
  globalThis.fetch = originalFetch
})

after(async () => {
  globalThis.fetch = originalFetch
  if (storageDescriptor) Object.defineProperty(globalThis, 'sessionStorage', storageDescriptor)
  else delete globalThis.sessionStorage
  if (windowDescriptor) Object.defineProperty(globalThis, 'window', windowDescriptor)
  else delete globalThis.window
  await Promise.all([demoServer?.close(), apiServer?.close()])
})

test('email OTP auth requests code, verifies token, and manages sessionStorage', async () => {
  const calls = []
  globalThis.fetch = async (url, init) => {
    calls.push({ url, method: init.method, body: JSON.parse(init.body) })
    if (url.endsWith('/request-code')) {
      return Response.json({ cooldownSeconds: 60 })
    }
    return Response.json({
      accessToken: 'jwt-token-123',
      user: { id: 'u1', username: 'vanya_analyst', displayName: 'Ваня', role: 'user', balance: 1000 },
    })
  }

  const req = await authApi.requestEmailCode(' vanya@sporim.ru ')
  assert.equal(req.cooldownSeconds, 60)

  const verified = await authApi.verifyEmailCode('vanya@sporim.ru', ' 482910 ')
  assert.equal(verified.accessToken, 'jwt-token-123')
  assert.deepEqual(calls[0], {
    url: 'http://api.test/api/v1/auth/email/request-code',
    method: 'POST',
    body: { email: 'vanya@sporim.ru' },
  })
  assert.deepEqual(calls[1], {
    url: 'http://api.test/api/v1/auth/email/verify-code',
    method: 'POST',
    body: { email: 'vanya@sporim.ru', code: '482910' },
  })

  authApi.saveSession(verified.accessToken)
  assert.equal(authApi.getAccessToken(), 'jwt-token-123')
  authApi.clearSession()
  assert.equal(authApi.getAccessToken(), null)
  assert.deepEqual(dispatchedEvents, ['sporim:session-changed', 'sporim:session-changed'])
})

test('oauthLogin posts externalAuthToken and surfaces API fieldErrors', async () => {
  globalThis.fetch = async (url, init) => {
    assert.equal(url, 'http://api.test/api/v1/auth/oauth/telegram')
    assert.deepEqual(JSON.parse(init.body), { externalAuthToken: 'vanya_analyst' })
    return Response.json({
      accessToken: 'tg-jwt',
      isNewUser: false,
      user: { id: 'u1', username: 'vanya_analyst', displayName: 'Ваня' },
    })
  }
  const ok = await authApi.oauthLogin('telegram', 'vanya_analyst')
  assert.equal(ok.accessToken, 'tg-jwt')

  globalThis.fetch = async () => Response.json(
    { code: 'VALIDATION_ERROR', message: 'Ошибка', fieldErrors: { externalAuthToken: ['Неверный токен'] } },
    { status: 400 },
  )
  await assert.rejects(
    authApi.oauthLogin('vk', 'bad'),
    err => err instanceof authApi.ApiRequestError && err.message === 'Неверный токен' && err.status === 400,
  )
})

test('updateMyProfile sends PATCH /api/v1/me with bearer token and returns updated profile', async () => {
  store.set('sporim.accessToken', 'my-jwt')
  globalThis.fetch = async (url, init) => {
    assert.equal(url, 'http://api.test/api/v1/me')
    assert.equal(init.method, 'PATCH')
    assert.equal(init.headers.Authorization, 'Bearer my-jwt')
    assert.deepEqual(JSON.parse(init.body), {
      displayName: 'Иван Аналитик',
      email: 'ivan@sporim.ru',
      notificationsEnabled: false,
    })
    return Response.json({
      id: 'u1',
      username: 'vanya_analyst',
      displayName: 'Иван Аналитик',
      email: 'ivan@sporim.ru',
      notificationsEnabled: false,
      role: 'user',
      balance: 1000,
      createdAt: '2026-10-01T00:00:00Z',
      stats: { totalPredictions: 1, resolvedPredictions: 0, winsCount: 0, winRate: 0, currentStreak: 0, maxStreak: 0, rankCode: 'novice' },
    })
  }

  const updated = await profileApi.updateMyProfile({
    displayName: 'Иван Аналитик',
    email: 'ivan@sporim.ru',
    notificationsEnabled: false,
  })
  assert.equal(updated.displayName, 'Иван Аналитик')
  assert.equal(updated.notificationsEnabled, false)
})

test('fetchPublicProfile and fetchLeaderboard forward query parameters and handle 404', async () => {
  const seenUrls = []
  globalThis.fetch = async url => {
    seenUrls.push(url)
    if (url.includes('/users/missing')) {
      return Response.json({ code: 'USER_NOT_FOUND', message: 'Не найден' }, { status: 404 })
    }
    if (url.includes('/users/')) {
      return Response.json({ id: 'u1', username: 'vanya_analyst', displayName: 'Ваня' })
    }
    return Response.json([{ rankPosition: 1, username: 'vanya_analyst', displayName: 'Ваня', winRate: 70, winsCount: 7, totalResolved: 10, rankCode: 'strategist' }])
  }

  const publicProfile = await profileApi.fetchPublicProfile('vanya_analyst', true)
  assert.equal(publicProfile.username, 'vanya_analyst')
  const leaders = await profileApi.fetchLeaderboard('esports', 25)
  assert.equal(leaders.length, 1)
  assert.equal(seenUrls[0], 'http://api.test/api/v1/users/vanya_analyst?portfolioMode=true')
  assert.equal(seenUrls[1], 'http://api.test/api/v1/leaderboard?category=esports&limit=25')

  await assert.rejects(
    profileApi.fetchPublicProfile('missing', false),
    err => err instanceof authApi.ApiRequestError && err.status === 404,
  )

  const demoLeaders = await profileDemoApi.fetchLeaderboard('macro')
  assert.ok(demoLeaders.length > 0)
  const demoUser = await profileDemoApi.fetchPublicProfile(demoLeaders[0].username, false)
  assert.equal(demoUser.username, demoLeaders[0].username)
})

test('fetchProof loads server proof and demo proof by shortCode', async () => {
  globalThis.fetch = async url => {
    assert.equal(url, 'http://api.test/api/v1/proofs/k9x2mP8q')
    return Response.json({
      shortCode: 'k9x2mP8q',
      outcomeTitle: 'Да',
      stakeAmount: 250,
      createdAt: '2026-10-18T09:47:00Z',
      author: { username: 'vanya_analyst', displayName: 'Ваня', rankCode: 'strategist', winRate: 68.4 },
      event: { id: 'e1', slug: 'final', title: 'Финал', category: 'esports', status: 'open', eventDate: '2026-10-18T15:00:00Z' },
    })
  }
  const proof = await proofsApi.fetchProof('k9x2mP8q')
  assert.equal(proof.shortCode, 'k9x2mP8q')

  const openEvent = mockEvents.find(item => item.status === 'open')
  assert.ok(openEvent)
  const key = '11111111-2222-3333-4444-555555555555'
  const created = await predictionsApi.submitPrediction(
    { ...openEvent, acceptUntil: '2099-12-31T12:00:00Z' },
    { outcomeId: openEvent.outcomes[0].id, stake: 50, estimatedProbability: 75 },
    key,
    true,
  )
  assert.ok(created.prediction.shortCode.startsWith('demo-'))
  const demoProof = await proofsDemoApi.fetchProof(created.prediction.shortCode)
  assert.equal(demoProof.isDemo, true)
  assert.equal(demoProof.estimatedProbability, 75)
  assert.equal(demoProof.event.id, openEvent.id)
})

test('formatOutcomeBadge handles YES, NO, DRAW and arbitrary multi-outcome codes', () => {
  assert.equal(formatters.formatOutcomeBadge({ code: 'YES', title: 'Да' }, 0), 'Да')
  assert.equal(formatters.formatOutcomeBadge({ code: 'NO', title: 'Нет' }, 1), 'Нет')
  assert.equal(formatters.formatOutcomeBadge({ code: 'DRAW', title: 'Ничья' }, 2), 'Ничья')
  assert.equal(formatters.formatOutcomeBadge({ code: 'TEAM_A', title: 'Команда А' }, 0), 'TEAM_A')
  assert.equal(formatters.formatOutcomeBadge({ code: 'VERY_LONG_OUTCOME_CODE_NAME', title: 'Длинный' }, 2), '#3')
  assert.equal(formatters.formatRank('strategist'), 'Стратег')
})
