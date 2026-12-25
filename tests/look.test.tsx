import { expect, test } from 'claude-code/testing'

declare const setTimeout: (run: () => void, ms: number) => unknown

const row = {
  plugin: 'glass-tiles',
  component: 'AbovePrompt',
  requestId: 'glass-tiles',
  surface: 'desktop',
  props: { hasSurvey: false },
} as any

test('sets the whole look at the start, and draws the tiles on desktop', async ($, on) => {
  let sets = 0
  let look: any
  on('theme.set', (_, e) => {
    sets++
    look = e
    return { value: { isDrawn: true } } as any
  })
  on('session.start', (_, e) => ({ cwd: e.cwd }))
  await $.session.start({ cwd: '/', surface: 'desktop', isInteractive: true })

  expect(sets).toBe(1) // a second set would mean the style was refused
  expect(look.backdrop.scene).toBe('tiles')
  expect(Object.keys(look.style).length).toBe(3)

  const ui = await $.ui.mount({
    plugin: 'glass-tiles',
    component: 'Backdrop',
    requestId: 'glass-tiles',
    surface: 'desktop',
    props: { scene: 'tiles', plugin: 'glass-tiles' },
  } as any)
  expect((await ui.find({ type: 'Shader' })) !== undefined).toBe(true)
  await ui.unmount()
})

test('trip? starts one window, however often it is pressed, and turns itself off after', async ($, on) => {
  let starts = 0
  let end = () => {}
  const closed = new Promise<void>(done => (end = done))
  on('process.hookEnv', () => ({ value: { CLAUDE_PLUGIN_DATA: 'C:/data' } }) as any)
  on('fs.exists', () => ({ value: true }) as any)
  on('process.spawn', async function* () {
    starts++
    await closed
    return { value: { code: 0, signal: null } }
  } as any)
  on('session.info', () => ({ value: { platform: 'windows' } }) as any)
  const ui = await $.ui.mount(row)
  const alt = async () => ((await ui.find({ type: 'Svg' })) as any)?.props.alt

  expect(await alt()).toBe('off')
  await ui.press({ key: 'trip' } as any)
  await ui.press({ key: 'trip' } as any)
  await new Promise<void>(done => setTimeout(done, 50))
  expect(starts).toBe(1)
  expect(await alt()).toBe('on')
  end()
  await new Promise<void>(done => setTimeout(done, 50))
  expect(await alt()).toBe('off')
  await ui.unmount()
})

const elsewhere = {
  'on a Mac': { platform: 'macos' },
  'on Linux': { platform: 'linux' },
  'in WSL': { platform: 'wsl' },
  'on the hosted server': { platform: 'windows', isHosted: true },
  'with the session on another computer': { platform: 'windows', isWorkspaceRemote: true },
}
for (const [where, info] of Object.entries(elsewhere)) {
  test(`offers no trip? ${where}`, async ($, on) => {
    on('session.info', () => ({ value: info }) as any)
    const ui = await $.ui.mount(row)
    expect(await ui.find({ key: 'trip' } as any)).toBe(undefined)
    await ui.unmount()
  })
}
