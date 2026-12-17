#!/usr/bin/env node
/**
 * Runs the three token generators (CSS, Compose, XAML) from shared/design/tokens.json.
 * Run: node shared/design/generate-tokens.mjs
 */
import { spawnSync } from 'node:child_process';
import { dirname, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
for (const script of ['generate-css.mjs', 'generate-compose.mjs', 'generate-xaml.mjs']) {
  const result = spawnSync(process.execPath, [resolve(here, script)], { stdio: 'inherit' });
  if (result.status !== 0) process.exit(result.status ?? 1);
}
