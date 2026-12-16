import { after, before, beforeEach, test } from 'node:test'
import assert from 'node:assert/strict'
import { createServer } from 'vite'
import { createElement } from 'react'
import { renderToStaticMarkup } from 'react-dom/server'

let vite, api, journal, event
const originalFetch = globalThis.fetch
const storageDescriptor = Object.getOwnPropertyDescriptor(globalThis, 'sessionStorage')
const store = new Map()
const attempt = {
  key: '07fa4f87-6df3-4227-b69b-af09f0c472ce',
  body: { outcomeId: 'yes', stake: 150, thesis: 'Мой аргумент' },
}
const selection = { outcomeId: 'yes', stake: 150 }

before(async () => {
  Object.defineProperty(globalThis, 'sessionStorage', { configurable: true, value: {
    getItem: key => store.get(key) ?? null,
    setItem: (key, value) => store.set(key, value),
    removeItem: key => store.delete(key),
  } })
  vite = await createServer({ server: { middlewareMode: true, hmr: false, watch: null },
    optimizeDeps: { noDiscovery: true, include: [] } })
  api = await vite.ssrLoadModule('/src/api/predictions.ts')
  journal = await vite.ssrLoadModule('/src/api/predictionAttempt.ts')
})
beforeEach(() => {
  store.clear()
  sessionStorage.setItem('sporim.accessToken', 'test-account')
  event = { id: 'event-A', title: 'Событие', status: 'open', myPrediction: null,
    acceptUntil: '2099-12-31T12:00:00Z', outcomes: [{ id: 'yes', title: 'Да', consensusPercent: 56 }] }
})
after(async () => {
  globalThis.fetch = originalFetch
  if (storageDescriptor) Object.defineProperty(globalThis, 'sessionStorage', storageDescriptor)
  else delete globalThis.sessionStorage
  await vite?.close()
})

async function saveAttempt(demo) {
  const slot = await journal.attemptSlot(event.id, demo)
  sessionStorage.setItem(slot, JSON.stringify(attempt))
  return slot
}

test('demo keeps the thesis, original time and exactly one debit on replay after closing', async () => {
  await saveAttempt(true)
  const before = api.getDemoWallet()
  const first = await api.submitPrediction(event, selection, attempt.key, true)
  event.acceptUntil = '2000-01-01T00:00:00Z'
  const second = await api.submitPrediction(event, selection, attempt.key, true)
  assert.equal(first.prediction.thesisText, attempt.body.thesis)
  assert.deepEqual(second.prediction, first.prediction)
  assert.equal(second.isDuplicateReplay, true)
  assert.equal(second.updatedBalance, before.balance - selection.stake)
  assert.equal(api.getDemoWallet().transactions.length, before.transactions.length + 1)
})

test('lost response can be replayed with the original body and key', async () => {
  const slot = await saveAttempt(false)
  const requests = []
  globalThis.fetch = async (_url, init) => {
    requests.push({ key: init.headers['Idempotency-Key'], body: init.body })
    if (requests.length === 1) throw new TypeError('offline')
    return Response.json({ prediction: { id: 'saved', createdAt: '2026-11-27T13:15:00Z' },
      updatedBalance: 850, isDuplicateReplay: true })
  }
  await assert.rejects(api.submitPrediction(event, selection, attempt.key, false), /offline/)
  const restored = journal.readAttempt(slot)
  const result = await api.submitPrediction(event, restored.body, restored.key, false)
  assert.deepEqual(requests[0], requests[1])
  assert.deepEqual(JSON.parse(requests[1].body), attempt.body)
  assert.equal(result.updatedBalance, 850)
  assert.equal(result.prediction.createdAt, '2026-11-27T13:15:00Z')
})

test('confirmed requests are isolated by account, event and demo mode', async () => {
  await saveAttempt(false)
  assert.equal(journal.readAttempt(await journal.attemptSlot(event.id, true)), null)
  assert.equal(journal.readAttempt(await journal.attemptSlot('another-event', false)), null)
  sessionStorage.setItem('sporim.accessToken', 'another-account')
  assert.equal(journal.readAttempt(await journal.attemptSlot(event.id, false)), null)
})

test('closed event and insufficient balance are definitive rejections', async () => {
  for (const [status, code] of [[409, 'EVENT_CLOSED'], [400, 'INSUFFICIENT_BALANCE']]) {
    globalThis.fetch = async () => Response.json({ code, message: 'Отказ' }, { status })
    await assert.rejects(api.submitPrediction(event, selection, attempt.key, false),
      err => err instanceof journal.PredictionRejected && err.closed === (status === 409))
  }
})

test('demo cancellation credits one refund and preserves the canceled prediction on replay', async () => {
  const submitted = await api.submitPrediction(event, selection, attempt.key, true)
  const id = submitted.prediction.id
  const canceled = await api.cancelPrediction(event, id, true)
  event.acceptUntil = '2000-01-01T00:00:00Z'
  const replay = await api.cancelPrediction(event, id, true)
  assert.deepEqual(replay, canceled)
  assert.equal(canceled.updatedBalance, submitted.updatedBalance + 105)
  assert.equal(api.getDemoPredictions(event)[0].canceledAt, canceled.prediction.canceledAt)
  const refunds = api.getDemoWallet().transactions.filter(t => t.reason === 'refund' && t.referenceId === id)
  assert.equal(refunds.length, 1)
  assert.equal(refunds[0].amountDelta, 105)
})

test('demo preserves older saves and allows identical bets and another bet after cancellation', async () => {
  const { prediction: first } = await api.submitPrediction(event, selection, attempt.key, true)
  const snapshot = JSON.parse(sessionStorage.getItem('sporim.demo-predictions'))
  snapshot.predictions[event.id] = first
  sessionStorage.setItem('sporim.demo-predictions', JSON.stringify(snapshot))

  const { prediction: second, updatedBalance } = await api.submitPrediction(event, selection, crypto.randomUUID(), true)
  assert.equal(updatedBalance, 700)
  await api.cancelPrediction(event, first.id, true)
  const { prediction: third } = await api.submitPrediction(event, selection, crypto.randomUUID(), true)
  const history = api.getDemoPredictions(event)
  assert.deepEqual(history.map(item => item.id), [third.id, second.id, first.id])
  assert.ok(history[2].canceledAt)
  assert.equal(api.getDemoWallet().balance, 655)
})

test('demo uses reciprocal odds and refunds from the locked coefficient', async () => {
  event.outcomes[0].consensusPercent = 29
  const { prediction } = await api.submitPrediction(event, { ...selection, stake: 100 }, attempt.key, true)
  assert.equal(prediction.coefficient, 3.45)
  assert.equal(api.demoCoefficient({ consensusPercent: 0 }, 2), 20)
  assert.equal(api.demoCoefficient({ consensusPercent: null }, 2), 2)
  event.outcomes[0].consensusPercent = 71
  const canceled = await api.cancelPrediction(event, prediction.id, true)
  assert.equal(canceled.prediction.cancellationQuote.refundAmount, 50)
})

test('stake preview rounds payout before subtracting the stake and handles missing odds', async () => {
  const { StakeSummary } = await vite.ssrLoadModule('/src/components/StakeSummary.tsx')
  function values(stake, coefficient) {
    const html = renderToStaticMarkup(createElement(StakeSummary, { stake, coefficient, balance: 1000 }))
    return Array.from(html.matchAll(/<dd[^>]*>([^<]+)<\/dd>/g), match => match[1])
  }
  assert.deepEqual(values(100, 3.45), ['3,45', '345 б.', '+245 б.', '900 б.'])
  assert.deepEqual(values(50, 1.41), ['1,41', '71 б.', '+21 б.', '950 б.'])
  assert.deepEqual(values(100), ['—', '—', '—', '900 б.'])
  assert.deepEqual(values(0, 2).slice(1, 3), ['0 б.', '0 б.'])
  assert.equal(values(1000, 2).at(-1), '0 б.')
})

test('balance drop blocks a new confirmation but never double-counts a pending request', async () => {
  const { PredictionReview } = await vite.ssrLoadModule('/src/components/PredictionReview.tsx')
  const review = pending => renderToStaticMarkup(createElement(PredictionReview, {
    attempt, outcome: 'Да', balance: 50, busy: false, pending,
  }))
  assert.match(review(false), /disabled="">Подтвердить прогноз/)
  assert.match(review(false), /Недостаточно баллов/)
  assert.doesNotMatch(review(true), /disabled|Баланс после ставки|Недостаточно баллов/)
  assert.match(review(true), /Повторить отправку/)
})
