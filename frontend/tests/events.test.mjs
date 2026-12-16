import { after, before, test } from 'node:test'
import assert from 'node:assert/strict'
import { createServer } from 'vite'

let demo, server, api, realApi, mockEvents, originals
const originalFetch = globalThis.fetch
const windowDescriptor = Object.getOwnPropertyDescriptor(globalThis, 'window')
const filters = { search: '', category: 'all', onlyActive: false }

before(async () => {
  Object.defineProperty(globalThis, 'window', {
    configurable: true, value: { setTimeout: resolve => setTimeout(resolve, 0) },
  })
  const config = { server: { middlewareMode: true, hmr: false, watch: null },
    optimizeDeps: { noDiscovery: true, include: [] } }
  demo = await createServer({ ...config, define: { 'import.meta.env.VITE_USE_MOCK_API': '"true"' } })
  server = await createServer({ ...config, define: { 'import.meta.env.VITE_USE_MOCK_API': '"false"' } })
  api = await demo.ssrLoadModule('/src/api/events.ts')
  realApi = await server.ssrLoadModule('/src/api/events.ts')
  const data = await demo.ssrLoadModule('/src/data/mockEvents.ts')
  mockEvents = data.mockEvents
  originals = [...mockEvents]
  mockEvents.splice(0, mockEvents.length, ...Array.from({ length: 25 }, (_, index) => ({
    ...originals[0], id: `page-event-${index}`, title: `Событие ${index}`,
    category: index < 23 ? 'esports' : 'macro',
  })))
})

after(async () => {
  globalThis.fetch = originalFetch
  if (windowDescriptor) Object.defineProperty(globalThis, 'window', windowDescriptor)
  else delete globalThis.window
  if (mockEvents && originals) mockEvents.splice(0, mockEvents.length, ...originals)
  await Promise.all([demo?.close(), server?.close()])
})

test('demo returns two disjoint pages and the full result count', async () => {
  const first = await api.getEvents(filters)
  const second = await api.getEvents(filters, 2)
  assert.equal(first.items.length, 20)
  assert.equal(second.items.length, 5)
  assert.equal(first.total, 25)
  assert.equal(second.total, 25)
  assert.equal(second.page, 2)
  assert.equal(second.pageSize, 20)
  assert.equal(new Set([...first.items, ...second.items].map(item => item.id)).size, 25)
})

test('demo filters before slicing a page, including empty results', async () => {
  const result = await api.getEvents({ ...filters, category: 'esports' }, 2)
  assert.equal(result.total, 23)
  assert.equal(result.items.length, 3)
  assert.ok(result.items.every(item => item.category === 'esports'))
  const empty = await api.getEvents({ ...filters, search: 'несуществующее' })
  assert.equal(empty.total, 0)
  assert.deepEqual(empty.items, [])
})

test('server request includes page, size, filters and a cancellation signal', async () => {
  const controller = new AbortController()
  const response = { items: [], total: 25, page: 2, pageSize: 20 }
  globalThis.fetch = async (url, init) => {
    const params = new URL(url).searchParams
    assert.equal(params.get('page'), '2')
    assert.equal(params.get('pageSize'), '20')
    assert.equal(params.get('search'), 'финал')
    assert.equal(params.get('category'), 'esports')
    assert.equal(params.get('onlyActive'), 'true')
    assert.equal(init.signal, controller.signal)
    return Response.json(response)
  }
  assert.deepEqual(await realApi.getEvents({ search: ' финал ', category: 'esports', onlyActive: true },
    2, controller.signal), response)
})
