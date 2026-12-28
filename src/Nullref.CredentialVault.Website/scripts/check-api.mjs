// `npm run check:api` fails when src/lib/api-schema.d.ts is not what openapi-typescript generates from the committed
// openapi.json, i.e. someone regenerated the contract without regenerating the client (or edited the generated file by
// hand). Fix with `npm run generate:api`.
//
// openapi.json is the real contract (since 27 Oct 2026), so the check is strict. The empty-placeholder branch below is only a
// safety net for a fresh clone before ApiSpecTest has run.
//
// Plain Node rather than a shell one-liner so it runs the same on Windows and Linux. Line endings are normalised before
// comparing, because git may check the file out as CRLF.

import { spawnSync } from 'node:child_process'
import { existsSync, mkdtempSync, readFileSync, rmSync } from 'node:fs'
import { tmpdir } from 'node:os'
import path from 'node:path'
import { fileURLToPath } from 'node:url'

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..')
const spec = path.join(root, 'openapi.json')
const committed = path.join(root, 'src', 'lib', 'api-schema.d.ts')
const cli = path.join(root, 'node_modules', 'openapi-typescript', 'bin', 'cli.js')

const parsed = JSON.parse(readFileSync(spec, 'utf8'))
if (!parsed.paths || Object.keys(parsed.paths).length === 0) {
  console.warn(
    'check:api: WARNING openapi.json is the empty placeholder, so there is no contract to check against. ' +
      'Run the WebsiteApi.Tests in Debug (ApiSpecTest writes openapi.json), then `npm run generate:api`, ' +
      'then replace the interim types in src/lib/types.ts with aliases of the generated schema.',
  )
  process.exit(0)
}

const dir = mkdtempSync(path.join(tmpdir(), 'cv-api-schema-'))
const fresh = path.join(dir, 'api-schema.d.ts')

try {
  const run = spawnSync(process.execPath, [cli, spec, '-o', fresh], { cwd: root, stdio: ['ignore', 'ignore', 'inherit'] })
  if (run.status !== 0) {
    console.error('check:api: openapi-typescript failed')
    process.exit(run.status ?? 1)
  }

  const normalise = (file) => readFileSync(file, 'utf8').replace(/\r\n/g, '\n')
  if (!existsSync(committed)) {
    console.error('check:api: src/lib/api-schema.d.ts is missing. Run `npm run generate:api`.')
    process.exit(1)
  }
  if (normalise(committed) !== normalise(fresh)) {
    console.error('check:api: src/lib/api-schema.d.ts is out of date with openapi.json. Run `npm run generate:api` and commit the result.')
    process.exit(1)
  }
  console.log('check:api: src/lib/api-schema.d.ts matches openapi.json')
} finally {
  rmSync(dir, { recursive: true, force: true })
}
