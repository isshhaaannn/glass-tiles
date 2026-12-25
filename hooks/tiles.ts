import {
  PI, abs, buffer, clamp, composer, cos, dot, exp, floor, fract, length, max, min, mix, mod, normalize,
  picture, pow, shader, sin, size, smoothstep, sqrt, step, tanh, time, vec2, vec3, vec4,
} from 'claude-code/shader'

// ---- the dials ----
const TILE = 22 // points per tile
const LOOP = 48 // seconds for orb > ring > infinity > helix > droplets > orb
const DIM = 0.34 // overall brightness
const SQUEEZE = 2.6 // how hard highlights are held down, so text stays readable

const N = 64
const TAU = 2 * PI

// One pass of the loop. Every term below runs whole cycles of it, so it has no seam.
const phase = () => fract(time / LOOP)

const rise = (x: number) => {
  const f = clamp((x - 0.3) / 0.7, 0, 1)
  return f * f * f * (f * (6 * f - 15) + 10)
}
// How much of act k shows at t: the five acts always add up to 1.
const act = (t: number, k: number) => {
  const d = mod(fract(t) * 5 - k + 1, 5)
  return d < 1 ? rise(d) : d < 2 ? 1 - rise(d - 1) : 0
}

// 64 points of light: x, y, energy, and floor(width * 100) + hue
const lights = buffer({ size: [N, 1], float: 32, filter: 'nearest' }, p => {
  const t = phase()
  const i = floor(p.cell.x)
  const s = i / N
  const a = TAU * s
  const r0 = fract(i * 0.61803 + 0.21)
  const r1 = fract(i * 0.75488 + 0.47)
  const late = t - 0.022 * cos(a) - 0.022

  const b0 = a + TAU * t
  const orb = vec2(vec2(cos(b0), sin(b0)) * (1.8 + 0.2 * sin(TAU * 5 * t)) * sqrt(r0))
  const b = a - TAU * t
  const R = 3.05 + 0.16 * sin(3 * b + TAU * 2 * t)
  const ring = vec2(vec2(cos(b) * 1.04, sin(b)) * R)
  const infinity = vec2(6.3 * cos(b), 3 * sin(2 * b))
  const x = 9.4 * cos(b)
  const helix = vec2(x, 2.75 * sin(0.62 * x - TAU * 3 * t) * tanh(2.6 * sin(b)))
  const k = floor(s * 6)
  const c = TAU * (k / 6 + t) + 0.5
  const rr = 0.62 * sqrt(r1)
  const drops = vec2(
    (5.4 + 0.9 * sin(k * 2.1)) * cos(c) + rr * cos(TAU * r0),
    (2.75 + 0.5 * cos(k * 1.7)) * sin(c) + rr * sin(TAU * r0),
  )

  const w0 = act(late, 0)
  const w1 = act(late, 1)
  const w2 = act(late, 2)
  const w3 = act(late, 3)
  const w4 = act(late, 4)
  const at = vec2(orb * w0 + ring * w1 + infinity * w2 + helix * w3 + drops * w4)
  const run = 0.5 + 0.5 * cos(TAU * (s - 2 * t))
  const comet = 1.9 * run * run
  const energy =
    0.099 * w0 +
    0.383 * w1 * mix(1, comet, 0.72) +
    0.495 * w2 * mix(1, comet, 0.62) +
    0.585 * w3 * mix(1, comet, 0.45) +
    0.338 * w4
  const width = 1.02 * w0 + 0.62 * w1 + 0.6 * w2 + 0.6 * w3 + 0.66 * w4
  const hue = 0.5 + (0.5 - 0.3 * w0) * cos(TAU * (s + t) + 0.6)
  return vec4(at, energy, floor(width * 100) + clamp(hue, 0, 1) * 0.99)
})

const ramp = (x: number, a: vec3, b: vec3, c: vec3, d: vec3, e: vec3) => {
  let r = vec3(a * smoothstep(0, 0.22, x))
  r = mix(r, b, smoothstep(0.12, 0.4, x))
  r = mix(r, c, smoothstep(0.36, 0.6, x))
  r = mix(r, d, smoothstep(0.56, 0.8, x))
  return mix(r, e, smoothstep(0.78, 0.98, x))
}

// The points of light melted together, in color. Its alpha is the raw strength.
const field = buffer({ size: [256, 160], float: 16, filter: 'mipmap' }, p => {
  const unit = sqrt((size.x / 16) * (size.y / 9)) // the shapes are drawn in a 16 by 9 frame
  const at = vec2(((p.uv - 0.5) * size) / unit)
  let f = 0
  let h = 0
  for (let i = 0; i < N; i++) {
    const l = lights.at(vec2(i, 0))
    const d = vec2(at - l.xy)
    const w = floor(l.w) / 100
    const g = l.z * exp(-dot(d, d) / max(2 * w * w, 0.01))
    f += g
    h += g * fract(l.w)
  }
  h = h / max(f, 0.00001)
  const x = 1 - exp(-f * 1.15)
  const warm = ramp(x, vec3(0.016, 0.014, 0.34), vec3(0.17, 0.03, 0.95), vec3(0.8, 0.04, 0.72), vec3(1.5, 0.08, 0.5), vec3(2.2, 0.26, 0.62))
  const cool = ramp(x, vec3(0.01, 0.018, 0.34), vec3(0.05, 0.07, 1.1), vec3(0.05, 0.2, 1.45), vec3(0.05, 0.4, 1.7), vec3(0.12, 0.68, 2))
  // a ripple rolls out as the droplets land
  const u = fract(phase() + 0.035) / 0.3
  const swell = u < 1 ? pow(sin(PI * clamp(u, 0, 1)), 1.5) * 0.9 : 0
  const rd = length(at) - u * 11
  const ripple = swell * exp(-rd * rd * 0.9) * (1 - x)
  return vec4(mix(warm, cool, smoothstep(0.22, 0.92, h)) + vec3(0.02, 0.022, 0.3) * ripple, x)
})

// Which way the light leans at each spot, worked out once at low size so the tiles read it cheaply.
const leans = buffer({ size: [128, 80], float: 16 }, p => {
  const e = vec2(72 / size)
  return vec4(
    field.sample(vec2(p.uv + vec2(e.x, 0)), 2).a - field.sample(vec2(p.uv - vec2(e.x, 0)), 2).a,
    field.sample(vec2(p.uv + vec2(0, e.y)), 2).a - field.sample(vec2(p.uv - vec2(0, e.y)), 2).a,
    0,
    1,
  )
})

const tiles = picture(p => {
  const q = vec2((p.point - size / 2) / TILE)
  const c = vec2(floor(q) + 0.5)
  const l = vec2(q - c)
  const look = (at: vec2, lod: number) => field.sample(vec2(0.5 + (at * TILE) / size), lod)

  const mid = look(c, 1.5)
  const lean = leans.sample(vec2(0.5 + (c * TILE) / size)).xy

  // a rounded square with a domed edge
  const half = 0.945
  const round = 0.34
  const m = vec2(l * 2)
  const b = vec2(abs(m) - (half - round))
  const sd = length(max(b, 0)) + min(max(b.x, b.y), 0) - round
  const edge = clamp(1 + sd / 0.5, 0, 1)
  const out = normalize(vec2(m * m * m + 0.00001))
  const slope = edge * edge * edge * (0.35 + 0.65 * edge)

  // refraction, red and blue bent by different amounts
  const base = vec2(c + l * 0.92)
  const bend = vec2(out * slope * 2.6 + lean * 0.5)
  const near = look(vec2(base - bend * 0.76), 0.6)
  const far = look(vec2(base - bend * 1.24), 0.6)
  let glass = vec3(near.r, (near.g + far.g) / 2, far.b)
  glass = mix(glass, mid.rgb, 0.18 * (1 - edge * edge))

  const diag = dot(l, vec2(-0.55, 0.83))
  let col = vec3(
    vec3(0.0042, 0.0046, 0.0085) * (1 + 1.6 * diag) +
      vec3(0.01, 0.011, 0.018) * edge * edge * edge +
      glass * (0.8 + 0.24 * diag),
  )
  // rims: a cool key from the top left, and light borrowed from the neighbours
  const n1 = (sd + 0.08) / 0.06
  const n2 = (sd + 0.16) / 0.14
  const line = exp(-n1 * n1)
  const soft = exp(-n2 * n2)
  const key = pow(max(dot(out, vec2(-0.6, 0.8)), 0), 2.5)
  const back = pow(max(dot(out, vec2(0.6, -0.8)), 0), 4)
  const cold = vec3(0.62, 0.72, 1)
  col = vec3(col + cold * (line * (key * 0.2 + back * 0.06 + 0.006) + soft * key * 0.02))
  const next = look(vec2(q + out * 1.1), 1)
  col = vec3(col + next.rgb * (line * 0.42 + soft * 0.13))
  const sheen = smoothstep(0.1, 0.55, diag + dot(lean, vec2(-0.5, 0.6))) * (1 - edge * edge)
  col = vec3(col + cold * sheen * (0.006 + 0.03 * mid.a))

  // open seams glow with the raw light
  const raw = look(q, 0)
  const lum = dot(raw.rgb, vec3(0.25, 0.6, 0.15))
  const hot = vec3(max(mix(vec3(lum), raw.rgb, 1.35), 0) * 1.35)
  const soften = (2 * p.px) / TILE
  col = mix(col, hot, smoothstep(-soften, soften, sd))

  // the message box: a sheet of darker, sharp glass under it, so it stands out with no border
  const low = vec2(composer.xy * size)
  const high = vec2(composer.zw * size)
  const mid2 = vec2((low + high) / 2)
  const reach = vec2(abs(p.point - mid2) - (high - low) / 2 + 16)
  const box = length(max(reach, 0)) + min(max(reach.x, reach.y), 0) - 16
  const inside = smoothstep(1.5, -1.5, box) * step(40, high.x - low.x)
  const shine = clamp((p.point.y - low.y) / max(high.y - low.y, 1), 0, 1)
  col = mix(col, vec3(col * 0.22 + vec3(0.02, 0.021, 0.042) * (0.5 + shine)), inside)

  // a wide halo stands in for bloom, then dim and squeeze
  col = vec3(col + look(q, 4).rgb * 0.05)
  const v = vec2((p.uv - 0.5) * vec2(1, 0.8))
  col = vec3(col * (1 - 0.75 * dot(v, v)))
  col = vec3((col * DIM) / (1 + SQUEEZE * dot(col, vec3(0.2126, 0.7152, 0.0722))))
  col = clamp(col, 0, 1)
  const srgb = vec3(mix(col * 12.92, 1.055 * pow(max(col, 0.000001), 1 / 2.4) - 0.055, step(0.0031308, col)))
  // still grain, so dark gradients don't band
  const grain = fract(52.9829189 * fract(dot(p.pixel, vec2(0.06711056, 0.00583715)))) - 0.5
  return vec4(clamp(srgb + grain * 0.008, 0, 1), 1)
})

export default shader({ fps: 30, passes: [lights, field, leans, tiles] })
