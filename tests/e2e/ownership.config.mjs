import { defineConfig } from '@playwright/test';
import { partiesConfig } from './playwright.config.ts';

const port = Number(process.env.PARTIES_OWNERSHIP_PORT);
const outputDir = process.env.PARTIES_OWNERSHIP_OUTPUT;
if (!(port > 0 && port <= 65535) || !outputDir) throw new Error('ownership fixture inputs are required');

export default defineConfig({
  testDir: './config-tests',
  testMatch: 'ownership.fixture.spec.mjs',
  reporter: 'line',
  retries: 0,
  outputDir,
  webServer: {
    command: 'node config-tests/ownership-server.mjs',
    url: `http://127.0.0.1:${port}`,
    reuseExistingServer: partiesConfig({}).webServer.reuseExistingServer,
    timeout: 5_000,
  },
});
