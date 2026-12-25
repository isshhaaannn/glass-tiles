// node build.mjs <where the page goes>: what the mod does on the first press
import { readFileSync, writeFileSync } from 'node:fs'
import { tripPage } from '../../hooks/trip-page.ts'
const read = name => readFileSync(new URL(`../../hooks/${name}`, import.meta.url), 'utf8')
writeFileSync(process.argv[2], tripPage(read('trip.html'), read('trip.cs')))
