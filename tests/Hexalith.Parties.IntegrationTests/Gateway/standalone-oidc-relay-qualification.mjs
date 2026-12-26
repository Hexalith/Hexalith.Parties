import { createRequire } from 'node:module';
import path from 'node:path';
import { writeFile } from 'node:fs/promises';

const configPath = process.argv[2];
if (!configPath) {
  throw new Error('Usage: node standalone-oidc-relay-qualification.mjs <config.json>');
}

const fs = await import('node:fs/promises');
const config = JSON.parse(await fs.readFile(configPath, 'utf8'));
const requireFromE2e = createRequire(path.join(config.repositoryRoot, 'tests', 'e2e', 'package.json'));
const { chromium } = requireFromE2e('playwright');

function assert(condition, message) {
  if (!condition) {
    throw new Error(`ASSERTION FAILED: ${message}`);
  }
}

async function fetchTraffic() {
  const res = await fetch(`${config.proxyControlUrl}__qual/traffic`);
  assert(res.ok, `Proxy traffic fetch failed: ${res.status}`);
  return await res.json();
}

async function setDegradedHeader(age) {
  const suffix = age === null ? '' : `?age=${encodeURIComponent(age)}`;
  const res = await fetch(`${config.proxyControlUrl}__qual/degraded${suffix}`);
  assert(res.ok, `Proxy degraded toggle failed: ${res.status}`);
}

async function keycloakAdminToken() {
  const body = new URLSearchParams({
    grant_type: 'password',
    client_id: 'admin-cli',
    username: 'admin',
    password: 'admin',
  });
  const res = await fetch(`${config.keycloakBaseUrl}/realms/master/protocol/openid-connect/token`, {
    method: 'POST',
    body,
  });
  assert(res.ok, `Keycloak master admin token failed: ${res.status}`);
  return (await res.json()).access_token;
}

async function updateLifespan(seconds) {
  const token = await keycloakAdminToken();
  const headers = { Authorization: `Bearer ${token}`, 'Content-Type': 'application/json' };
  const realmRes = await fetch(`${config.keycloakBaseUrl}/admin/realms/hexalith`, { headers });
  assert(realmRes.ok, `Fetch realm failed: ${realmRes.status}`);
  const realm = await realmRes.json();
  realm.accessTokenLifespan = seconds;
  const putRealm = await fetch(`${config.keycloakBaseUrl}/admin/realms/hexalith`, {
    method: 'PUT',
    headers,
    body: JSON.stringify(realm),
  });
  assert(putRealm.ok, `Update realm lifespan failed: ${putRealm.status}`);

  const clientsRes = await fetch(`${config.keycloakBaseUrl}/admin/realms/hexalith/clients?clientId=hexalith-parties-ui`, { headers });
  assert(clientsRes.ok, `Fetch UI client failed: ${clientsRes.status}`);
  const clients = await clientsRes.json();
  const client = clients[0];
  client.attributes = { ...(client.attributes ?? {}), 'access.token.lifespan': String(seconds) };
  const putClient = await fetch(`${config.keycloakBaseUrl}/admin/realms/hexalith/clients/${client.id}`, {
    method: 'PUT',
    headers,
    body: JSON.stringify(client),
  });
  assert(putClient.ok, `Update UI client lifespan failed: ${putClient.status}`);
}

async function logoutKeycloakUser(userId) {
  const token = await keycloakAdminToken();
  const res = await fetch(`${config.keycloakBaseUrl}/admin/realms/hexalith/users/${userId}/logout`, {
    method: 'POST',
    headers: { Authorization: `Bearer ${token}` },
  });
  assert(res.ok, `Logout Keycloak user ${userId} failed: ${res.status}`);
}

function attachArtifactCollectors(page, label, collector) {
  page.on('response', async (response) => {
    const url = response.url();
    if (!url.startsWith(config.uiBaseUrl)) {
      return;
    }
    const headers = await response.allHeaders().catch(() => ({}));
    collector.httpResponses.push({
      label,
      url,
      status: response.status(),
      headers,
    });
    const contentType = headers['content-type'] ?? '';
    if (contentType.includes('text/html') || contentType.includes('application/json') || contentType.includes('text/plain')) {
      const text = await response.text().catch(() => '');
      collector.htmlBodies.push({ label, url, text });
    }
  });
  page.on('websocket', (ws) => {
    ws.on('framereceived', (frame) => {
      if (typeof frame.payload === 'string') {
        collector.wsFrames.push({ label, direction: 'in', payload: frame.payload });
      }
    });
    ws.on('framesent', (frame) => {
      if (typeof frame.payload === 'string') {
        collector.wsFrames.push({ label, direction: 'out', payload: frame.payload });
      }
    });
  });
}

function isKeycloakLoginUrl(url) {
  return url.origin === config.keycloakBaseUrl
    && (url.pathname.includes('/protocol/openid-connect/auth') || url.pathname.includes('/login-actions/authenticate'));
}

async function signInViaKeycloak(page, targetPath, username, password) {
  await page.goto(`${config.uiBaseUrl}${targetPath}`, { waitUntil: 'domcontentloaded' });
  await page.waitForURL(isKeycloakLoginUrl, { timeout: 30000 });
  await page.locator('#username').waitFor({ state: 'visible', timeout: 15000 });
  await page.fill('#username', username);
  await page.fill('#password', password);
  await Promise.all([
    page.waitForURL((url) => url.origin === config.uiBaseUrl && url.pathname === targetPath, { timeout: 30000 }),
    page.click('#kc-login'),
  ]);
}

async function waitInteractive(page) {
  await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor({ state: 'visible', timeout: 30000 });
}

async function fillFluentInput(page, labelText, value) {
  const input = page.getByRole('textbox', { name: labelText, exact: true });
  await input.waitFor({ state: 'visible', timeout: 15000 });
  await input.fill(value);
  await input.blur();
}

async function captureBrowserStorageAndCookies(context, page, label, collector) {
  const cookies = await context.cookies();
  collector.cookies.push({ label, cookies });
  const storage = await page.evaluate(() => ({
    localStorage: Object.entries(window.localStorage),
    sessionStorage: Object.entries(window.sessionStorage),
  })).catch(() => ({ localStorage: [], sessionStorage: [] }));
  collector.storage.push({ label, storage });
}

const collector = {
  cookies: [],
  storage: [],
  httpResponses: [],
  htmlBodies: [],
  wsFrames: [],
  phases: {},
};

const browser = await chromium.launch({ headless: true });
try {
  // === PHASE 1: Real OIDC Authorization Code sign-in & concurrent own-data reads (REQ-01, REQ-06) ===
  const contextA = await browser.newContext({ locale: 'en-US', timezoneId: 'UTC' });
  const contextB = await browser.newContext({ locale: 'en-US', timezoneId: 'UTC' });
  const pageA = await contextA.newPage();
  const pageB = await contextB.newPage();
  attachArtifactCollectors(pageA, 'userA', collector);
  attachArtifactCollectors(pageB, 'userB', collector);

  await Promise.all([
    signInViaKeycloak(pageA, '/me', 'consumer-a', 'consumer-a-pass'),
    signInViaKeycloak(pageB, '/me', 'consumer-b', 'consumer-b-pass'),
  ]);

  await pageA.getByRole('main').getByText('Alice Alpha').waitFor({ state: 'visible', timeout: 30000 });
  await pageB.getByRole('main').getByText('Bob Beta').waitFor({ state: 'visible', timeout: 30000 });
  assert(await pageA.getByRole('main').getByText('Bob Beta').count() === 0, 'User A page must never contain User B data');
  assert(await pageB.getByRole('main').getByText('Alice Alpha').count() === 0, 'User B page must never contain User A data');
  await pageA.getByRole('status').filter({ hasText: 'Up to date' }).waitFor({ state: 'visible', timeout: 15000 });
  await pageB.getByRole('status').filter({ hasText: 'Up to date' }).waitFor({ state: 'visible', timeout: 15000 });

  // Concurrent reads across both signed-in browsers
  for (let round = 0; round < 3; round++) {
    await Promise.all([
      pageA.reload({ waitUntil: 'domcontentloaded' }),
      pageB.reload({ waitUntil: 'domcontentloaded' }),
    ]);
    await Promise.all([
      pageA.getByRole('main').getByText('Alice Alpha').waitFor({ state: 'visible', timeout: 30000 }),
      pageB.getByRole('main').getByText('Bob Beta').waitFor({ state: 'visible', timeout: 30000 }),
    ]);
  }
  const trafficAfterPhase1 = await fetchTraffic();
  const phase1ReadsA = trafficAfterPhase1.filter((r) => r.requestAggregateId === config.partyIdA && r.statusCode === 200);
  const phase1ReadsB = trafficAfterPhase1.filter((r) => r.requestAggregateId === config.partyIdB && r.statusCode === 200);
  assert(phase1ReadsA.length >= 4, `Expected >=4 gateway reads for party A, saw ${phase1ReadsA.length}`);
  assert(phase1ReadsB.length >= 4, `Expected >=4 gateway reads for party B, saw ${phase1ReadsB.length}`);
  assert(phase1ReadsA.every((r) => r.subject === config.consumerASubject && r.algorithm === 'RS256' && r.partyIdClaim === config.partyIdA),
    'Every party A read must carry consumer-a RS256 OIDC JWT');
  assert(phase1ReadsB.every((r) => r.subject === config.consumerBSubject && r.algorithm === 'RS256' && r.partyIdClaim === config.partyIdB),
    'Every party B read must carry consumer-b RS256 OIDC JWT');
  collector.phases.phase1ConcurrentReads = { readsA: phase1ReadsA.length, readsB: phase1ReadsB.length };

  // === PHASE 2: Cross-party URL tampering & cross-area Admin denial (REQ-06) ===
  const countBeforePhase2 = trafficAfterPhase1.length;
  await pageA.goto(`${config.uiBaseUrl}/me?partyId=${encodeURIComponent(config.partyIdB)}`, { waitUntil: 'domcontentloaded' });
  await pageA.getByRole('main').getByText('Alice Alpha').waitFor({ state: 'visible', timeout: 30000 });
  assert(await pageA.getByRole('main').getByText('Bob Beta').count() === 0, 'Cross-party query string on /me must not leak User B');

  await pageA.goto(`${config.uiBaseUrl}/me/edit?partyId=${encodeURIComponent(config.partyIdB)}`, { waitUntil: 'domcontentloaded' });
  await waitInteractive(pageA);
  await pageA.getByRole('main').getByText('Alice Alpha').waitFor({ state: 'visible', timeout: 30000 });
  assert(await pageA.getByRole('main').getByText('Bob Beta').count() === 0, 'Cross-party query string on /me/edit must not leak User B');

  await pageA.goto(`${config.uiBaseUrl}/admin/parties`, { waitUntil: 'domcontentloaded' });
  const adminListDeniedByMiddleware = new URL(pageA.url()).pathname === '/Account/AccessDenied';
  if (!adminListDeniedByMiddleware) {
    await pageA.getByRole('heading', { name: 'Forbidden' }).waitFor({ state: 'visible', timeout: 15000 });
    await pageA.getByText('An Admin role is required to view this area.').waitFor({ state: 'visible', timeout: 15000 });
  }
  assert(await pageA.getByText('Bob Beta').count() === 0, 'Consumer hitting /admin/parties must never see Party B');

  await pageA.goto(`${config.uiBaseUrl}/admin/parties/${encodeURIComponent(config.partyIdB)}`, { waitUntil: 'domcontentloaded' });
  const adminDetailDeniedByMiddleware = new URL(pageA.url()).pathname === '/Account/AccessDenied';
  if (!adminDetailDeniedByMiddleware) {
    await pageA.getByRole('heading', { name: 'Forbidden' }).waitFor({ state: 'visible', timeout: 15000 });
  }
  assert(await pageA.getByText('Bob Beta').count() === 0, 'Consumer hitting /admin/parties/{idB} must never see Party B');

  const trafficAfterPhase2 = await fetchTraffic();
  const phase2Traffic = trafficAfterPhase2.slice(countBeforePhase2);
  assert(phase2Traffic.every((r) => r.requestAggregateId !== config.partyIdB && r.requestOperation !== 'PartyIndex'),
    `User A cross-party/admin attempts must never query party B or PartyIndex: ${JSON.stringify(phase2Traffic)}`);
  collector.phases.phase2CrossPartyDenial = {
    userACalls: phase2Traffic.length,
    crossPartyCalls: 0,
    adminListDeniedByMiddleware,
    adminDetailDeniedByMiddleware,
  };

  // === PHASE 3: Concurrent persisted own-profile updates (REQ-02, REQ-06) ===
  await Promise.all([
    pageA.goto(`${config.uiBaseUrl}/me/edit`, { waitUntil: 'domcontentloaded' }),
    pageB.goto(`${config.uiBaseUrl}/me/edit`, { waitUntil: 'domcontentloaded' }),
  ]);
  await Promise.all([waitInteractive(pageA), waitInteractive(pageB)]);
  await Promise.all([
    pageA.getByRole('button', { name: 'Save changes', exact: true }).and(pageA.locator('fluent-button')).waitFor({ state: 'visible', timeout: 20000 }),
    pageB.getByRole('button', { name: 'Save changes', exact: true }).and(pageB.locator('fluent-button')).waitFor({ state: 'visible', timeout: 20000 }),
  ]);

  await fillFluentInput(pageA, 'First name', 'Alice-Live');
  await fillFluentInput(pageA, 'Last name', 'Alpha-Verified');
  await fillFluentInput(pageB, 'First name', 'Bob-Live');
  await fillFluentInput(pageB, 'Last name', 'Beta-Verified');

  await Promise.all([
    pageA.getByRole('button', { name: 'Save changes', exact: true }).and(pageA.locator('fluent-button')).click(),
    pageB.getByRole('button', { name: 'Save changes', exact: true }).and(pageB.locator('fluent-button')).click(),
  ]);

  // Wait for both updates to complete & project, then reload /me in both browsers
  const waitUpdated = async (page, expectedName) => {
    const deadline = Date.now() + 30000;
    while (Date.now() < deadline) {
      await page.goto(`${config.uiBaseUrl}/me`, { waitUntil: 'domcontentloaded' });
      if (await page.getByRole('main').getByText(expectedName).isVisible().catch(() => false)) {
        await page.getByRole('status').filter({ hasText: 'Up to date' }).waitFor({ state: 'visible', timeout: 10000 });
        return;
      }
      await page.waitForTimeout(500);
    }
    throw new Error(`Timed out waiting for persisted update '${expectedName}' on /me`);
  };
  await Promise.all([
    waitUpdated(pageA, 'Alice-Live Alpha-Verified'),
    waitUpdated(pageB, 'Bob-Live Beta-Verified'),
  ]);
  assert(await pageA.getByRole('main').getByText('Bob-Live').count() === 0, 'User A must not see User B updated name');
  assert(await pageB.getByRole('main').getByText('Alice-Live').count() === 0, 'User B must not see User A updated name');

  const trafficAfterPhase3 = await fetchTraffic();
  const updateCmdsA = trafficAfterPhase3.filter((r) => r.path.includes('/api/v1/commands') && r.requestAggregateId === config.partyIdA && r.statusCode === 202);
  const updateCmdsB = trafficAfterPhase3.filter((r) => r.path.includes('/api/v1/commands') && r.requestAggregateId === config.partyIdB && r.statusCode === 202);
  assert(updateCmdsA.length >= 1 && updateCmdsA.every((r) => r.subject === config.consumerASubject && r.algorithm === 'RS256'),
    'Party A update command must relay consumer-a RS256 JWT');
  assert(updateCmdsB.length >= 1 && updateCmdsB.every((r) => r.subject === config.consumerBSubject && r.algorithm === 'RS256'),
    'Party B update command must relay consumer-b RS256 JWT');
  collector.phases.phase3PersistedUpdates = { updateCmdsA: updateCmdsA.length, updateCmdsB: updateCmdsB.length };

  // === PHASE 4: Authenticated GDPR relay on /me/consent and /me/privacy (REQ-03) ===
  await pageA.goto(`${config.uiBaseUrl}/me/consent`, { waitUntil: 'domcontentloaded' });
  await waitInteractive(pageA);
  const marketingSwitch = pageA.getByRole('switch', { name: 'Marketing emails', exact: true });
  await marketingSwitch.waitFor({ state: 'visible', timeout: 20000 });
  assert((await marketingSwitch.getAttribute('aria-checked')) === 'false', 'Marketing emails consent should start Off');
  await marketingSwitch.click();

  // Wait for RecordConsent projection to persist on reload
  {
    const deadline = Date.now() + 30000;
    let persisted = false;
    while (Date.now() < deadline) {
      await pageA.waitForTimeout(500);
      await pageA.goto(`${config.uiBaseUrl}/me/consent`, { waitUntil: 'domcontentloaded' });
      const sw = pageA.getByRole('switch', { name: 'Marketing emails', exact: true });
      await sw.waitFor({ state: 'visible', timeout: 15000 });
      if ((await sw.getAttribute('aria-checked')) === 'true') {
        persisted = true;
        break;
      }
    }
    assert(persisted, 'Marketing emails consent grant did not persist after reload');
  }

  // Navigate to /me/privacy -> Art.30 processing records + Art.20 export + erasure request & cancel
  await pageA.goto(`${config.uiBaseUrl}/me/privacy`, { waitUntil: 'domcontentloaded' });
  await waitInteractive(pageA);
  await pageA.getByRole('heading', { name: 'Data privacy' }).waitFor({ state: 'visible', timeout: 20000 });

  // Export my data
  const exportBtn = pageA.getByRole('button', { name: 'Export my data', exact: true }).and(pageA.locator('fluent-button'));
  await exportBtn.waitFor({ state: 'visible', timeout: 15000 });
  await exportBtn.click();
  await pageA.getByRole('button', { name: 'Download JSON', exact: true }).and(pageA.locator('fluent-button')).waitFor({ state: 'visible', timeout: 20000 });

  // Request deletion + cancel deletion request
  const deleteBtn = pageA.getByRole('button', { name: 'Delete my data', exact: true }).and(pageA.locator('fluent-button'));
  await deleteBtn.click();
  const confirmDeleteBtn = pageA.getByRole('button', { name: 'Confirm delete my data', exact: true }).and(pageA.locator('fluent-button'));
  await confirmDeleteBtn.waitFor({ state: 'visible', timeout: 10000 });
  await confirmDeleteBtn.click();

  // Wait for RequestErasureAsync to render the pending cancellable state in-place, then also verify across reload
  {
    const cancelBtn = pageA.getByRole('button', { name: 'Cancel deletion request', exact: true }).and(pageA.locator('fluent-button'));
    const deadline = Date.now() + 30000;
    let cancelReady = false;
    try {
      await cancelBtn.waitFor({ state: 'visible', timeout: 10000 });
      cancelReady = true;
    } catch {
      while (Date.now() < deadline) {
        await pageA.goto(`${config.uiBaseUrl}/me/privacy`, { waitUntil: 'domcontentloaded' });
        await waitInteractive(pageA);
        if (await cancelBtn.isVisible().catch(() => false)) {
          cancelReady = true;
          break;
        }
        await pageA.waitForTimeout(1000);
      }
    }
    assert(cancelReady, 'Cancel deletion request button never became available after EraseParty');
    await cancelBtn.click();
  }
  await pageA.getByText('Deletion request cancelled.').waitFor({ state: 'visible', timeout: 20000 });

  const trafficAfterPhase4 = await fetchTraffic();
  const gdprOps = trafficAfterPhase4
    .filter((r) => r.requestAggregateId === config.partyIdA && r.subject === config.consumerASubject)
    .map((r) => `${r.requestOperation}:${r.statusCode}`);
  assert(gdprOps.some((o) => o.includes('RecordConsent') && o.endsWith(':202')), `Expected RecordConsent:202 in ${JSON.stringify(gdprOps)}`);
  assert(gdprOps.some((o) => o.includes('GetProcessingRecords') && o.endsWith(':200')), `Expected GetProcessingRecords:200 in ${JSON.stringify(gdprOps)}`);
  assert(gdprOps.some((o) => o.includes('ExportPartyData') && o.endsWith(':200')), `Expected ExportPartyData:200 in ${JSON.stringify(gdprOps)}`);
  assert(gdprOps.some((o) => o.includes('EraseParty') && o.endsWith(':202')), `Expected EraseParty:202 in ${JSON.stringify(gdprOps)}`);
  assert(gdprOps.some((o) => o.includes('CancelPartyErasure') && o.endsWith(':202')), `Expected CancelPartyErasure:202 in ${JSON.stringify(gdprOps)}`);
  collector.phases.phase4GdprRelay = { observedOperations: [...new Set(gdprOps)] };

  // === PHASE 5: Degraded header continuity alongside live OIDC auth (REQ-08) ===
  const countBeforePhase5 = trafficAfterPhase4.length;
  await setDegradedHeader('42');
  try {
    await pageA.goto(`${config.uiBaseUrl}/me`, { waitUntil: 'domcontentloaded' });
    await pageA.getByRole('main').getByText('Alice-Live Alpha-Verified').waitFor({ state: 'visible', timeout: 20000 });
  } finally {
    await setDegradedHeader(null);
  }
  const trafficAfterPhase5 = await fetchTraffic();
  const phase5Degraded = trafficAfterPhase5.slice(countBeforePhase5).filter(
    (r) => r.requestAggregateId === config.partyIdA && r.statusCode === 200 && r.responseServiceDegraded === 'true' && r.responseStaleDataAge === '42');
  assert(phase5Degraded.length >= 1 && phase5Degraded.every((r) => r.subject === config.consumerASubject && r.algorithm === 'RS256'),
    'Expected authenticated degraded-header read for consumer-a');
  collector.phases.phase5DegradedHeaders = { degradedReads: phase5Degraded.length };

  await captureBrowserStorageAndCookies(contextA, pageA, 'userA', collector);
  await captureBrowserStorageAndCookies(contextB, pageB, 'userB', collector);
  await contextA.close();
  await contextB.close();

  // === PHASE 6: Real OIDC token expiry on BOTH read (REQ-04) and interactive write (REQ-05) ===
  await updateLifespan(12);
  const contextA2 = await browser.newContext({ locale: 'en-US', timezoneId: 'UTC' });
  const contextB2 = await browser.newContext({ locale: 'en-US', timezoneId: 'UTC' });
  const pageA2 = await contextA2.newPage();
  const pageB2 = await contextB2.newPage();
  attachArtifactCollectors(pageA2, 'userA2-expiry', collector);
  attachArtifactCollectors(pageB2, 'userB2-expiry', collector);

  await Promise.all([
    signInViaKeycloak(pageA2, '/me', 'consumer-a', 'consumer-a-pass'),
    signInViaKeycloak(pageB2, '/me/edit', 'consumer-b', 'consumer-b-pass'),
  ]);
  await Promise.all([
    pageA2.getByRole('main').getByText('Alice-Live Alpha-Verified').waitFor({ state: 'visible', timeout: 20000 }),
    waitInteractive(pageB2),
  ]);
  await pageB2.getByRole('main').getByText('Bob-Live Beta-Verified').waitFor({ state: 'visible', timeout: 20000 });
  // Prepare User B's interactive edit BEFORE token expires
  await fillFluentInput(pageB2, 'First name', 'Bob-Expired-Attempt');

  const trafficBeforeExpiry = await fetchTraffic();
  const shortLivedTokens = trafficBeforeExpiry.slice(trafficAfterPhase5.length).filter((r) => r.expiresUnix != null);
  assert(shortLivedTokens.length >= 2, `Expected short-lived tokens for user A2 & B2, saw ${shortLivedTokens.length}`);
  const maxExpMs = Math.max(...shortLivedTokens.map((r) => r.expiresUnix * 1000));
  const waitMs = Math.max(0, maxExpMs - Date.now()) + 2500;
  await pageA2.waitForTimeout(waitMs);

  // End Keycloak SSO sessions so /authentication/challenge visibly lands on Keycloak login instead of silent SSO re-issuance
  await logoutKeycloakUser(config.consumerASubject);
  await logoutKeycloakUser(config.consumerBSubject);

  const countAtExpiry = (await fetchTraffic()).length;

  // REQ-04: Expired read on /me must challenge with returnUrl=%2Fme and send ZERO gateway requests
  const challengeResponsesA2 = [];
  pageA2.on('response', (res) => {
    if (res.url().startsWith(config.uiBaseUrl)) {
      challengeResponsesA2.push({ url: res.url(), status: res.status(), location: res.headers()['location'] ?? null });
    }
  });
  await pageA2.goto(`${config.uiBaseUrl}/me`, { waitUntil: 'domcontentloaded' });
  await pageA2.waitForURL(isKeycloakLoginUrl, { timeout: 20000 });
  await pageA2.locator('#username').waitFor({ state: 'visible', timeout: 15000 });
  assert(challengeResponsesA2.some((r) => r.status === 302 && r.location && r.location.includes('/authentication/challenge?returnUrl=%2Fme')),
    `Expired read must 302 to /authentication/challenge?returnUrl=%2Fme, saw: ${JSON.stringify(challengeResponsesA2)}`);

  // REQ-05: Expired interactive write on already-open /me/edit must force-load challenge with returnUrl=%2Fme%2Fedit and send ZERO gateway requests
  const challengeRequestsB2 = [];
  pageB2.on('request', (req) => {
    if (req.url().startsWith(config.uiBaseUrl)) {
      challengeRequestsB2.push(req.url());
    }
  });
  await Promise.all([
    pageB2.waitForURL(isKeycloakLoginUrl, { timeout: 20000 }),
    pageB2.getByRole('button', { name: 'Save changes', exact: true }).and(pageB2.locator('fluent-button')).click(),
  ]);
  await pageB2.locator('#username').waitFor({ state: 'visible', timeout: 15000 });
  assert(challengeRequestsB2.some((u) => u.includes('/authentication/challenge?returnUrl=%2Fme%2Fedit')),
    `Expired interactive write must navigate to /authentication/challenge?returnUrl=%2Fme%2Fedit, saw: ${JSON.stringify(challengeRequestsB2)}`);

  const trafficAfterExpiry = await fetchTraffic();
  const postExpiryTraffic = trafficAfterExpiry.slice(countAtExpiry);
  assert(postExpiryTraffic.length === 0, `Expired read & write must send ZERO gateway requests, saw: ${JSON.stringify(postExpiryTraffic)}`);
  collector.phases.phase6Expiry = {
    waitMs,
    expiredReadChallenged: true,
    expiredInteractiveWriteChallenged: true,
    postExpiryGatewayCalls: postExpiryTraffic.length,
  };

  await captureBrowserStorageAndCookies(contextA2, pageA2, 'userA2-expiry', collector);
  await captureBrowserStorageAndCookies(contextB2, pageB2, 'userB2-expiry', collector);
  await contextA2.close();
  await contextB2.close();

  await writeFile(config.reportPath, JSON.stringify(collector, null, 2), 'utf8');
  console.log(JSON.stringify(collector.phases));
} catch (error) {
  const snapshots = [];
  for (const ctx of browser.contexts()) {
    for (const p of ctx.pages()) {
      const text = await p.locator('body').innerText().catch(() => '');
      snapshots.push({ url: p.url(), text: text.slice(0, 4000) });
    }
  }
  const recentTraffic = await fetchTraffic().then((t) => t.slice(-15)).catch(() => []);
  console.error('PAGE SNAPSHOTS ON FAILURE:', JSON.stringify(snapshots, null, 2));
  console.error('RECENT PROXY TRAFFIC:', JSON.stringify(recentTraffic, null, 2));
  console.error('COMPLETED PHASES:', JSON.stringify(collector.phases, null, 2));
  throw error;
} finally {
  await browser.close();
}
