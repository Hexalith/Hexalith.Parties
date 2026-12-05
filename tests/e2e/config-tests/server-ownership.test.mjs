import assert from 'node:assert/strict';
import { execFile } from 'node:child_process';
import { once } from 'node:events';
import { mkdtemp, rm } from 'node:fs/promises';
import { createServer } from 'node:http';
import { tmpdir } from 'node:os';
import path from 'node:path';
import { test } from 'node:test';
import { partiesConfig } from '../playwright.config.ts';

function runFixture() {
  return new Promise(resolve => {
    execFile('node', ['node_modules/@playwright/test/cli.js', 'test', '--config', 'ownership.config.mjs'],
      { timeout: 20_000 }, (error, stdout, stderr) => resolve({ code: error ? error.code ?? -1 : 0, stdout, stderr }));
  });
}

for (const ci of [false, true]) {
  for (const parentEnvironment of ['Test', 'Development']) {
    test(`managed server: CI=${ci}, parent=${parentEnvironment}`, async () => {
      const config = partiesConfig({ CI: ci ? 'true' : '', ASPNETCORE_ENVIRONMENT: parentEnvironment });
      const server = config.webServer;
      assert.equal(server.reuseExistingServer, false);
      assert.equal(server.url, config.use.baseURL);
      assert.equal(server.env.ASPNETCORE_ENVIRONMENT, 'Test');
      assert.equal(server.env.Hexalith__Parties__AccessibilitySpecimens__Enabled, 'true');
      assert.equal(server.env.Hexalith__Parties__AdminPortalE2E__Enabled, 'true');
      assert.match(server.command, /--no-launch-profile/);
      if (ci) {
        assert.match(server.command, /--configuration Release --no-build --no-restore/);
        assert.doesNotMatch(server.command, /UseHexalithProjectReferences=true/);
      } else {
        assert.match(server.command, /--configuration Debug/);
        assert.match(server.command, /UseHexalithProjectReferences=true/);
      }
    });
  }
  test(`explicit external server: CI=${ci}`, async () => {
    const config = partiesConfig({
      CI: ci ? 'true' : '', PLAYWRIGHT_SKIP_WEBSERVER: '1', BASE_URL: 'http://127.0.0.1:5099',
    });
    assert.equal(config.webServer, undefined);
    assert.equal(config.use.baseURL, 'http://127.0.0.1:5099');
  });
}

for (const occupied of [true, false]) {
  test(occupied ? 'Playwright rejects an unrelated listener' : 'Playwright starts and cleans up its managed fixture', async () => {
    const listener = createServer((_request, response) => response.end('unrelated server'));
    const directory = await mkdtemp(path.join(tmpdir(), 'parties-server-ownership-'));
    const previousPort = process.env.PARTIES_OWNERSHIP_PORT;
    const previousOutput = process.env.PARTIES_OWNERSHIP_OUTPUT;
    const previousOccupied = process.env.PARTIES_OWNERSHIP_OCCUPIED;
    try {
      listener.listen(0, '127.0.0.1');
      await once(listener, 'listening');
      const port = listener.address().port;
      if (!occupied) {
        await new Promise(resolve => listener.close(resolve));
      }
      process.env.PARTIES_OWNERSHIP_PORT = String(port);
      process.env.PARTIES_OWNERSHIP_OUTPUT = directory;
      process.env.PARTIES_OWNERSHIP_OCCUPIED = occupied ? '1' : '';
      const result = await runFixture();
      assert.equal(result.code, occupied ? 1 : 0, result.stdout + result.stderr);
      if (occupied) {
        assert.match(result.stdout + result.stderr, /already used/);
      } else {
        assert.match(result.stdout + result.stderr, /1 passed/);
        // Binding the same port proves that Playwright released the managed listener.
        listener.listen(port, '127.0.0.1');
        await once(listener, 'listening');
      }
    } finally {
      if (previousPort === undefined) delete process.env.PARTIES_OWNERSHIP_PORT;
      else process.env.PARTIES_OWNERSHIP_PORT = previousPort;
      if (previousOutput === undefined) delete process.env.PARTIES_OWNERSHIP_OUTPUT;
      else process.env.PARTIES_OWNERSHIP_OUTPUT = previousOutput;
      if (previousOccupied === undefined) delete process.env.PARTIES_OWNERSHIP_OCCUPIED;
      else process.env.PARTIES_OWNERSHIP_OCCUPIED = previousOccupied;
      listener.closeAllConnections();
      await new Promise(resolve => listener.close(resolve));
      await rm(directory, { recursive: true, force: true });
    }
  });
}
