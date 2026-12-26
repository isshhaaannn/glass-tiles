import type { Elements, EngineInterface, Register, ThemeMessageRule, ThemeSetArgs } from 'claude-code'

import { makeColors } from './make-colors.js'
import { tripPage } from './trip-page'

const { theme, problems } = makeColors({
  label: 'Glass Tiles',
  only: 'dark',
  roles: { accent: '#8a86ff', danger: '#ff6b81', success: '#5fd3a2', warning: '#f2b36b', pro: '#e58ad0' },
  dark: {
    gray: {
      anchors: {
        'surface-0': '#08090f',
        'surface-1': '#0d0f18',
        'surface-2': '#141725',
        'surface-3': '#1a1e2f',
        'text-primary': '#f3f3fa',
        'text-secondary': '#cfd1e2',
        'text-muted': '#b4b7cf',
      },
    },
  },
})

// The app draws its own hairlines from this white. Lilac softens them, and any darker hides switch knobs.
if (theme.inputs.dark) {
  theme.inputs.dark['gray-0'] = '#d2d0f8'
}

// Glass: a dark fill the tiles still show through, a soft top-left sheen and a drop shadow. No border.
const glass = (body: string, sheen: string) =>
  ({
    backgroundColor: `rgba(${body}, 0.8)`,
    fill: {
      gradient: {
        angle: 155,
        stops: [
          { at: 0, color: `rgba(${sheen}, 0.13)` },
          { at: 0.4, color: `rgba(${sheen}, 0.03)` },
          { at: 1, color: `rgba(${sheen}, 0.05)` },
        ],
      },
    },
    shadow: { y: 4, blur: 14, color: 'rgba(0, 0, 0, 0.45)' },
  }) as const

const reply: ThemeMessageRule = {
  ...glass('10, 12, 20', '190, 200, 255'),
  color: 'text-primary',
  radius: 14,
  paddingX: 16,
  paddingY: 12,
}

const LOOK: ThemeSetArgs = {
  colors: theme,
  backdrop: { scene: 'tiles', glass: { blur: 0, tint: '#0b0d17', opacity: 0 } },
  overrideColorScheme: 'dark',
}

const STYLE: ThemeSetArgs['style'] = {
  AssistantMessage: reply,
  // yours: violet glass, so the two sides are easy to tell apart
  UserMessage: { ...reply, ...glass('38, 30, 74', '214, 200, 255'), radius: [16, 16, 4, 16] },
  ToolUse: {
    ...glass('16, 19, 31', '190, 200, 255'),
    color: 'text-secondary',
    radius: 10,
    paddingX: 10,
    paddingY: 4,
    shadow: 'none',
  },
}

// Shown alone on phones, under Reduce Motion, and wherever the shader can't run.
const STILL = `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1920 1080" preserveAspectRatio="xMidYMid slice">
<defs>
<filter id="b" x="-20%" y="-30%" width="140%" height="160%"><feGaussianBlur stdDeviation="38"/></filter>
<linearGradient id="g" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="#93304f"/><stop offset=".3" stop-color="#7a2168"/><stop offset=".55" stop-color="#4a249c"/><stop offset="1" stop-color="#2a45b0"/></linearGradient>
<linearGradient id="t" x1="0" y1="0" x2=".7" y2="1"><stop offset="0" stop-color="#1c2030" stop-opacity=".5"/><stop offset="1" stop-color="#05060a" stop-opacity=".5"/></linearGradient>
<pattern id="p" width="30" height="30" patternUnits="userSpaceOnUse"><rect x=".8" y=".8" width="28.4" height="28.4" rx="5" fill="url(#t)" stroke="#aab4ff" stroke-opacity=".1"/></pattern>
</defs>
<rect width="1920" height="1080" fill="#05060a"/>
<path d="M960 540C760 250 260 220 240 540C260 860 760 830 960 540C1160 250 1660 220 1680 540C1660 860 1160 830 960 540Z" fill="none" stroke="url(#g)" stroke-width="110" filter="url(#b)"/>
<rect width="1920" height="1080" fill="url(#p)"/>
</svg>`

// Every Windows has this compiler.
const CSC = 'C:\\Windows\\Microsoft.NET\\Framework64\\v4.0.30319\\csc.exe'
const TRIP = 7 // raise it whenever trip.cs, trip.html or trip-page.ts changes

// A mod can't open a window on a phone, so there trip? is a link to the same visual. The page job in test.yml puts it here.
const WEB = 'https://isshhaaannn.github.io/glass-tiles/'

const knob = (isOn: boolean) =>
  `<svg xmlns="http://www.w3.org/2000/svg" width="36" height="20" viewBox="0 0 36 20"><rect width="36" height="20" rx="10" fill="${isOn ? '#8a86ff' : '#787ca0'}" fill-opacity="${isOn ? 0.9 : 0.4}"/><circle cx="${isOn ? 26 : 10}" cy="10" r="7" fill="#fff"/></svg>`

// The command that shows the visual here. Its program or page is built once per version, so later trips start at once.
const built = async ($: EngineInterface) => {
  const { CLAUDE_PLUGIN_DATA: data } = await $.process.hookEnv()
  const hooks = `${$.plugin.root}/hooks`
  const { platform } = await $.session.info()
  if (platform === 'windows') {
    const exe = `${data}\\trip-${TRIP}.exe`
    if (!(await $.fs.exists(exe))) {
      const refs = ['/r:System.Windows.Forms.dll', '/r:System.Drawing.dll']
      const made = await $.process.run([CSC, '/nologo', '/target:winexe', `/out:${exe}`, ...refs, 'trip.cs'], { cwd: hooks })
      if (made.exitCode !== 0) {
        throw new Error(made.stdout)
      }
    }
    return [exe]
  }
  const page = `${data}/trip-${TRIP}.html`
  if (!(await $.fs.exists(page))) {
    await $.fs.write(page, tripPage(await $.fs.read(`${hooks}/trip.html`), await $.fs.read(`${hooks}/trip.cs`)))
  }
  return platform === 'macos'
    ? ['/usr/bin/osascript', '-l', 'JavaScript', `${hooks}/trip-mac.js`, page]
    : ['python3', `${hooks}/trip-linux.py`, page]
}

// "trip?": the visual alone fades in over the app, and its own switch fades it out.
let isTripping = false

const trip = async ($: EngineInterface) => {
  if (isTripping) {
    return
  }
  isTripping = true
  $.ui.invalidate('ui.render')
  let trouble = ''
  try {
    const argv = await built($)
    for await (const { stream, text } of $.process.spawn({ argv })) {
      trouble += stream === 'stderr' ? text : ''
    }
  } catch (error) {
    trouble = String(error)
  }
  isTripping = false
  $.ui.invalidate('ui.render')
  if (trouble) {
    $.ui.log(trouble)
    $.ui.toast('trip? could not start. The README says what it needs.')
  }
}

// The visual opens on the computer the session runs on, so that has to be this one.
const canTrip = async ($: EngineInterface) => {
  const { platform, isHosted, isWorkspaceRemote } = await $.session.info()
  return ['windows', 'macos', 'linux'].includes(platform ?? '') && !isHosted && !isWorkspaceRemote
}

type Parts = Pick<Elements['desktop'], 'Box' | 'Button' | 'Svg' | 'Text'>

const tripSwitch = ({ Box, Button, Svg, Text }: Parts, onPress: () => void) => {
  return (
    <Button key="trip" label="trip?" plain onPress={onPress}>
      <Box flexDirection="row" gap="sm" alignItems="center">
        <Text>trip?</Text>
        <Svg source={knob(isTripping)} alt={isTripping ? 'on' : 'off'} width={36} height={20} />
      </Box>
    </Button>
  )
}

export const register: Register = on => {
  on('session.start', async ($, e, next) => {
    const unpainted = problems.find(line => line.startsWith("Desktop won't paint"))
    if (unpainted !== undefined) {
      $.ui.toast(unpainted)
    }
    try {
      await $.theme.set({ ...LOOK, style: STYLE })
    } catch (error) {
      $.ui.log(String(error)) // a build that doesn't take style still gets the rest
      await $.theme.set(LOOK)
    }
    await $.command.register({ name: 'trip', description: 'Get the link to the trip? visual, for a phone', immediate: true })
    return next(e)
  })

  // For phone apps that draw nothing of a mod's, so never ask for the link below.
  on('command.run', { command: 'trip' }, () => ({ text: `Open trip? in your browser: ${WEB}`, isTextDisplayOnly: true }))

  on('ui.render', { component: 'Backdrop' }, ($, e, next) => {
    if ((e.surface !== 'desktop' && e.surface !== 'mobile') || e.props.scene !== 'tiles') {
      return next(e)
    }
    const { Shader, Svg } = $.ui.resolve(e)
    return (
      <Shader module="./tiles.ts">
        <Svg source={STILL} alt="Slow coloured light behind a grid of small glass tiles" />
      </Shader>
    )
  })

  // The Pulse mod's strip holds the switch in its middle. Without that strip it gets a row of its own.
  on('ui.render', { plugin: 'glass-tiles', component: 'trip' }, async ($, e, next) =>
    e.surface === 'desktop' && (await canTrip($)) ? tripSwitch($.ui.resolve(e), () => void trip($)) : next(e),
  )
  on('ui.render', { component: 'AbovePrompt' }, async ($, e, next) => {
    if (e.surface === 'mobile' && !e.props.hasSurvey) {
      const { Box, Link } = $.ui.resolve(e)
      return (
        <Box width="100%" flexDirection="row" justifyContent="center">
          <Link href={WEB} label="trip?" />
        </Box>
      )
    }
    if (e.surface !== 'desktop' || e.props.hasSurvey || !(await canTrip($))) {
      return next(e)
    }
    const ui = $.ui.resolve(e)
    return (
      <ui.Box width="100%" flexDirection="row" justifyContent="center">
        {tripSwitch(ui, () => void trip($))}
      </ui.Box>
    )
  })
  on('ui.render', { component: 'AbovePromptList' }, ($, e, next) => {
    const { rows } = e.props
    const hasStrip = e.surface === 'desktop' && rows.some(row => row.plugin === 'pulse')
    return next(hasStrip ? { ...e, props: { ...e.props, rows: rows.filter(row => row.plugin !== 'glass-tiles') } } : e)
  })
}
