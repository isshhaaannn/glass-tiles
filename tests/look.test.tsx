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
  let command = ''
  on('command.register', (_: any, e: any) => {
    command = e.name
    return { value: undefined } as any
  })
  await $.session.start({ cwd: '/', surface: 'desktop', isInteractive: true })

  expect(command).toBe('trip')
  expect((await $.command.run({ command: 'trip' } as any)).text?.includes('https://isshhaaannn.github.io/glass-tiles/')).toBe(true)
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

const launchers = {
  macos: ['/usr/bin/osascript', '-l', 'JavaScript', 'trip-mac.js', '/data/trip-'],
  linux: ['python3', 'trip-linux.py', '/data/trip-'],
}
for (const [platform, parts] of Object.entries(launchers)) {
  test(`trip? builds its page once and opens it on ${platform}`, async ($, on) => {
    let argv: string[] = []
    let page = ''
    on('session.info', () => ({ value: { platform } }) as any)
    on('process.hookEnv', () => ({ value: { CLAUDE_PLUGIN_DATA: '/data' } }) as any)
    on('fs.exists', () => ({ value: false }) as any)
    on('fs.read', (_: any, e: any) => ({ value: e.path.endsWith('.cs') ? 'const string Head = @"a<b";' : "const S = 'SHADERS'" }) as any)
    on('fs.write', (_: any, e: any) => {
      page = e.text
      return { value: undefined } as any
    })
    on('process.spawn', async function* (_: any, e: any) {
      argv = [...e.argv]
      return { value: { code: 0, signal: null } }
    } as any)
    const ui = await $.ui.mount(row)
    await ui.press({ key: 'trip' } as any)
    await new Promise<void>(done => setTimeout(done, 50))
    expect(argv.length).toBe(parts.length)
    parts.forEach((part, i) => expect(argv[i]?.includes(part)).toBe(true))
    expect(page).toBe('const S = {"Head":"a\\u003cb"}')
    await ui.unmount()
  })
}

test('trip? is a link in the phone app, wherever the session runs', async ($, on) => {
  on('session.info', () => ({ value: { platform: 'linux', isHosted: true } }) as any)
  const ui = await $.ui.mount({ ...row, surface: 'mobile' })
  const link = (await ui.find({ type: 'Link' })) as any
  expect(link?.props.href).toBe('https://isshhaaannn.github.io/glass-tiles/')
  await ui.unmount()
})

const elsewhere = {
  'in WSL': { platform: 'wsl' },
  'on the hosted server': { platform: 'linux', isHosted: true },
  'with the session on another computer': { platform: 'macos', isWorkspaceRemote: true },
}
for (const [where, info] of Object.entries(elsewhere)) {
  test(`offers no trip? ${where}`, async ($, on) => {
    on('session.info', () => ({ value: info }) as any)
    const ui = await $.ui.mount(row)
    expect(await ui.find({ key: 'trip' } as any)).toBe(undefined)
    await ui.unmount()
  })
}
