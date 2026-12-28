import { Config } from '@remotion/cli/config';
import fs from 'node:fs';
import path from 'node:path';
// In Claude's cloud workspace Remotion reuses the pre-installed headless shell; on a normal machine it downloads its own on first render.
const base = '/opt/pw-browsers';
if (fs.existsSync(base)) {
  const dir = fs.readdirSync(base).find((d) => d.startsWith('chromium_headless_shell'));
  if (dir) {
    const sub = fs.readdirSync(path.join(base, dir)).find((d) => d.startsWith('chrome-headless-shell') || d.startsWith('chrome-linux'));
    const exe = sub && ['chrome-headless-shell', 'headless_shell'].map((n) => path.join(base, dir, sub, n)).find((f) => fs.existsSync(f));
    if (exe) Config.setBrowserExecutable(exe);
  }
}
Config.setOverwriteOutput(true);
Config.setChromiumOpenGlRenderer('swangle');
