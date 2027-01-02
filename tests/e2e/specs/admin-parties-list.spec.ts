import { qualifyFrontComposerAssets } from '../helpers/frontcomposer-assets.js';
import { expectNoBlockingAxeViolations } from '../helpers/a11y.js';
import { expectAccordionFocusClearance } from '../helpers/accordion-focus.js';
import { expectInteractiveShell } from '../helpers/interactive-shell.js';
import { portalAction } from '../helpers/portal-actions.js';
import { expect, test, type APIRequestContext, type BrowserContext, type Locator, type Page } from '../helpers/worker-fixture.js';
import { readFile } from 'node:fs/promises';
import { createHash } from 'node:crypto';

const ADMIN_ROUTE = '/admin/parties';
const ADMIN_COOKIE = 'parties-admin-e2e';
const REQUESTS_ROUTE = '/__parties/specimens/admin-portal/requests';
const RESET_ROUTE = '/__parties/specimens/admin-portal/reset';
const BASE_URL = process.env.BASE_URL ?? 'http://127.0.0.1:5072';

// Holding circuit negotiation lets blazor.web.js define Fluent's elements, so the prerendered form is live custom
// elements without any Blazor listener. Until the circuit renders, an Enter key press or a forced Save click would
// submit the form natively, so its fieldsets, Save and Cancel must stay disabled.
const NEGOTIATION_HELD_FORMS = [
  { path: `${ADMIN_ROUTE}/new`, heading: 'Create party', save: 'Create party', firstName: '' },
  { path: `${ADMIN_ROUTE}/ada-lovelace/edit`, heading: 'Edit party', save: 'Save changes', firstName: 'Ada' },
] as const;

test.describe('Admin parties list', () => {
  test.use({
    locale: 'en-US',
    timezoneId: 'UTC',
  });

  test.beforeEach(async ({ context, page, request }) => {
    await request.post(RESET_ROUTE);
    await enableAdminFixture(context);
    await page.setViewportSize({ width: 1280, height: 900 });
  });

  test('debounced display-name search combines with type and active filters', async ({ page, request }) => {
    await gotoAdmin(page);

    await chooseOption(page, 'Party type', 'Person');
    await chooseOption(page, 'Active state', 'Active');
    await page.getByRole('searchbox', { name: 'Search parties' }).fill('Ada');

    await expect(page.getByRole('button', { name: 'Ada Lovelace' })).toBeVisible();
    await expect(page.getByText('Display-name search only')).toBeVisible();
    await expect(page.getByRole('button', { name: 'Email' })).toBeDisabled();
    await expect(page.getByRole('button', { name: 'Identifier' })).toBeDisabled();

    await expect.poll(async () => {
      const latest = await latestSearchRequest(request);
      return `${latest?.query}|${latest?.type}|${latest?.active}|${latest?.page}`;
    }).toBe('Ada|Person|true|1');
  });

  test('normalized display-name search matches diacritics and keeps local fallback status polite', async ({ page, request }) => {
    await gotoAdmin(page);

    await chooseOption(page, 'Party type', 'Person');
    await chooseOption(page, 'Active state', 'Active');
    await page.getByRole('searchbox', { name: 'Search parties' }).fill('Elodie Brule');

    await expect(page.getByRole('button', { name: 'Élodie Brûlé' })).toBeVisible();
    await expect(page.getByRole('button', { name: 'Ada Lovelace' })).toHaveCount(0);
    await expect(page.getByRole('button', { name: 'Email' })).toBeDisabled();
    await expect(page.getByRole('button', { name: 'Identifier' })).toBeDisabled();

    const status = page.locator('.hx-parties-admin__status');
    await expect(status).toHaveAttribute('role', 'status');
    await expect(status).toHaveAttribute('aria-live', 'polite');
    await expect(status).toHaveText('Display-name search only');

    await expect.poll(async () => {
      const latest = await latestSearchRequest(request);
      return `${latest?.query}|${latest?.type}|${latest?.active}|${latest?.page}`;
    }).toBe('Elodie Brule|Person|true|1');
  });

  test('normalized display-name search keeps deterministic row ordering', async ({ page, request }) => {
    await gotoAdmin(page);

    await page.getByRole('searchbox', { name: 'Search parties' }).fill('Jose');

    await expect(page.getByRole('button', { name: 'Jose Alpha' })).toBeVisible();
    await expect(page.getByRole('button', { name: 'José Zeta' })).toBeVisible();
    await expect.poll(async () => {
      const latest = await latestSearchRequest(request);
      return `${latest?.query}|${latest?.page}`;
    }).toBe('Jose|1');
    await expect.poll(async () => page.locator('.hx-parties-admin__list')
      .getByRole('button')
      .evaluateAll((buttons) => buttons
        .map((button) => (button.textContent ?? '').trim())
        .filter((text) => text.includes('Jose') || text.includes('José'))))
      .toEqual(['Jose Alpha', 'José Zeta']);
  });

  test('next page preserves the current search criteria', async ({ page, request }) => {
    await gotoAdmin(page);

    await chooseOption(page, 'Party type', 'Organization');
    await chooseOption(page, 'Active state', 'Active');
    await page.getByRole('searchbox', { name: 'Search parties' }).fill('Paging');

    await expect(page.getByRole('button', { name: 'Paging Party 01' })).toBeVisible();
    await expect(page.getByRole('button', { name: 'Paging Party 21' })).toHaveCount(0);

    await expect(page.getByRole('button', { name: 'Paging Party 20' })).toBeVisible();
    await expect.poll(async () => {
      const latest = await latestSearchRequest(request);
      return `${latest?.query}|${latest?.type}|${latest?.active}|${latest?.page}`;
    }).toBe('Paging|Organization|true|1');
    await page.getByRole('button', { name: 'Next' }).click();

    await expect(page.getByRole('button', { name: 'Paging Party 21' })).toBeVisible();
    await expect.poll(async () => {
      const latest = await latestSearchRequest(request);
      return `${latest?.query}|${latest?.type}|${latest?.active}|${latest?.page}`;
    }).toBe('Paging|Organization|true|2');
  });

  test('degraded empty search replaces the grid and selection and announces freshness', async ({ page }) => {
    await gotoAdmin(page);
    const row = page.getByRole('button', { name: 'Ada Lovelace' });
    const detail = page.getByLabel('Party detail');
    await row.click();
    await expect(detail.getByRole('heading', { name: 'Ada Lovelace' })).toBeVisible();

    await page.getByRole('searchbox', { name: 'Search parties' }).fill('stale');

    const status = page.locator('.hx-parties-admin__status');
    await expect(status).toHaveAttribute('role', 'status');
    await expect(status).toHaveAttribute('aria-live', 'polite');
    await expect(status).toHaveText('Data may be stale or degraded');
    await expect(page.getByText('No parties match.')).toBeVisible();
    await expect(row).toHaveCount(0);
    await expect(detail).toHaveText('Select a party');
    const paging = page.locator('.hx-parties-admin__paging');
    await expect(paging).toContainText('Page 1 of 0, 0 total');
    await expect(paging.getByRole('button', { name: 'Previous' })).toBeDisabled();
    await expect(paging.getByRole('button', { name: 'Next' })).toBeDisabled();
  });

  test('empty search has a clear-filters recovery path', async ({ page }) => {
    await gotoAdmin(page);

    await page.getByRole('searchbox', { name: 'Search parties' }).fill('NoMatch');

    await expect(page.getByText('No parties match.')).toBeVisible();
    await page.locator('.hx-parties-admin__empty').getByRole('button', { name: 'Clear', exact: true }).click();

    await expect(page.getByRole('searchbox', { name: 'Search parties' })).toHaveValue('');
    await expect(page.getByRole('button', { name: 'Ada Lovelace' })).toBeVisible();
  });

  test('keyboard navigation opens a row and type-ahead focuses search', async ({ page }) => {
    await gotoAdmin(page);

    const gridRegion = page.locator('.hx-parties-admin__list');
    await gridRegion.focus();
    await page.keyboard.press('ArrowDown');
    await page.keyboard.press('Enter');

    await page.waitForURL('**/admin/parties/grace-hopper');
    await expect(page.getByRole('heading', { name: 'Grace Hopper' })).toBeVisible();

    await gotoAdmin(page);
    await gridRegion.focus();
    await page.keyboard.press('a');

    await expect(page.getByRole('searchbox', { name: 'Search parties' })).toBeFocused();
  });

  for (const forcedColors of ['none', 'active'] as const) {
    test(`GDPR operation focus rings clear nested accordion edges with forced colors ${forcedColors}`, async ({ page }) => {
      await page.emulateMedia({ forcedColors, reducedMotion: 'reduce' });
      await page.setViewportSize({ width: 390, height: 844 });
      await page.goto(`${ADMIN_ROUTE}/ada-lovelace/gdpr`);
      const detail = page.getByLabel('Party detail');
      await expect(detail.locator('h3[data-primary-destination="gdpr"]')).toBeFocused();
      await expectAccordionFocusClearance(portalAction(detail, 'Request erasure'));
      await expectAccordionFocusClearance(portalAction(detail, 'Processing records'));
    });
  }

  test('desktop row click and direct route render the existing party detail surface', async ({ page, request }, testInfo) => {
    await gotoAdmin(page);

    await page.getByRole('button', { name: 'Ada Lovelace' }).click();
    await page.waitForURL('**/admin/parties/ada-lovelace');

    const detail = page.getByLabel('Party detail');
    await expect(detail.getByRole('heading', { name: 'Ada Lovelace' })).toBeVisible();
    await expect(detail.locator('.party-state-badge', { hasText: 'Active' })).toBeVisible();
    await expect(detail.locator('.data-freshness-indicator [role="status"]')).toHaveText('Up to date');
    await expect(detail.getByRole('button', { name: 'Edit' })).toBeEnabled();
    await expect(detail.locator('.hx-parties-admin__gdpr > h3')).toHaveText('GDPR operations');
    await expect(detail.locator('.hx-parties-admin__gdpr > h3')).toBeVisible();
    await expect.poll(async () => (await latestDetailRequest(request))?.partyId).toBe('ada-lovelace');
    await expectNoBlockingAxeViolations(page, { route: `${ADMIN_ROUTE}/ada-lovelace`, artifactPath: testInfo.outputPath('axe-admin-detail.json') });

    await page.goto(`${ADMIN_ROUTE}/grace-hopper`);
    await expect(detail.getByRole('heading', { name: 'Grace Hopper' })).toBeVisible();
    await expect(detail.getByRole('heading', { name: 'Grace Hopper' })).toBeFocused();
    await expect.poll(async () => (await latestDetailRequest(request))?.partyId).toBe('grace-hopper');
  });

  test('direct GDPR route opens operations destination without browser-visible command/query calls or overflow', async ({ page, request }) => {
    const browserVisibleDataRequests: string[] = [];
    const nativeDialogs: string[] = [];
    page.on('request', (browserRequest) => {
      if (isBrowserVisiblePartiesDataRequest(browserRequest.url())) {
        browserVisibleDataRequests.push(browserRequest.url());
      }
    });
    page.on('dialog', async (dialog) => {
      nativeDialogs.push(dialog.type());
      await dialog.dismiss();
    });

    await page.setViewportSize({ width: 320, height: 640 });
    await page.goto(`${ADMIN_ROUTE}/grace-hopper/gdpr`);

    const detail = page.getByLabel('Party detail');
    await expect(detail.locator('h3[data-primary-destination="gdpr"]')).toBeVisible();
    await expect(detail.locator('h3[data-primary-destination="gdpr"]')).toBeFocused();
    await expect.poll(async () => (await latestDetailRequest(request))?.partyId).toBe('grace-hopper');
    await expect(portalAction(detail, 'Request erasure')).toBeEnabled();
    await expect(detail.getByRole('button', { name: 'Refresh erasure status' })).toBeEnabled();
    await expect(detail.getByRole('button', { name: 'Restrict processing' })).toBeEnabled();
    await expect(portalAction(detail, 'Export party data')).toBeEnabled();
    await expect(portalAction(detail, 'Processing records')).toBeEnabled();
    await expect(detail.getByRole('button', { name: 'Retry verification' })).toHaveCount(0);
    await expect(detail.getByText('Certificate unavailable')).toBeVisible();
    await expect(detail.getByText('Blocked on accepted EventStore-fronted Parties client/gateway contract')).toBeVisible();

    await detail.getByRole('textbox', { name: 'Channel id', exact: true }).fill('news-email');
    await detail.getByRole('textbox', { name: 'Purpose', exact: true }).fill('newsletter');
    await expect(detail.getByRole('button', { name: 'Add consent' })).toBeEnabled();
    await detail.getByRole('textbox', { name: 'Restriction reason', exact: true }).fill('contains-sensitive-operator-note');

    await portalAction(detail, 'Processing records').click();
    await expect(detail.getByRole('status').filter({ hasText: 'Operation completed' })).toBeVisible();
    await expect(detail.getByRole('definition').filter({ hasText: /^GdprOperationRecorded$/ })).toBeVisible();

    await page.evaluate(() => {
      document.documentElement.style.zoom = '2';
    });

    await detail.getByRole('button', { name: 'Restrict processing' }).click();
    const restrictConfirmation = detail.getByRole('group', { name: 'Confirm restriction' });
    await expect(restrictConfirmation).toBeVisible();
    await expect(restrictConfirmation.getByRole('status')).toHaveText('Confirmation opened.');
    await expect(page.getByRole('dialog')).toHaveCount(0);
    await expect(detail.getByText('Restrict processing for the selected party?')).toBeVisible();
    await expect(detail.getByText('contains-sensitive-operator-note')).toHaveCount(0);
    await detail.getByRole('button', { name: 'Cancel' }).click();
    await expect(restrictConfirmation).toHaveCount(0);
    await expect.poll(async () => (await latestRestrictionRequest(request))?.partyId ?? null).toBe(null);
    await expect.poll(async () => (await gdprRequestCounts(request)).restriction).toBe(0);

    await detail.getByRole('button', { name: 'Restrict processing' }).click();
    await expect(detail.getByRole('group', { name: 'Confirm restriction' })).toBeVisible();
    await detail.getByRole('group', { name: 'Confirm restriction' }).getByRole('button', { name: 'Confirm' }).click();
    await expect(detail.getByRole('status').filter({ hasText: 'Saved - updating...' })).toBeVisible();
    await expect(detail.locator('.party-state-badge', { hasText: 'Restricted' })).toBeVisible();
    await expect.poll(async () => (await latestRestrictionRequest(request))?.partyId).toBe('grace-hopper');
    await expect.poll(async () => (await gdprRequestCounts(request)).restriction).toBe(1);
    expect(JSON.stringify(await requestSnapshot(request))).not.toContain('contains-sensitive-operator-note');
    await expect(detail.getByText('contains-sensitive-operator-note')).toHaveCount(0);

    await detail.getByRole('button', { name: 'Lift restriction' }).click();
    const liftConfirmation = detail.getByRole('group', { name: 'Confirm lift restriction' });
    await expect(liftConfirmation).toBeVisible();
    await expect(liftConfirmation.getByRole('status')).toHaveText('Confirmation opened.');
    await expect(page.getByRole('dialog')).toHaveCount(0);
    await detail.getByRole('button', { name: 'Cancel' }).click();
    await expect(liftConfirmation).toHaveCount(0);
    await expect.poll(async () => (await latestLiftRestrictionRequest(request))?.partyId ?? null).toBe(null);
    await expect.poll(async () => (await gdprRequestCounts(request)).liftRestriction).toBe(0);

    await detail.getByRole('button', { name: 'Lift restriction' }).click();
    await expect(detail.getByRole('group', { name: 'Confirm lift restriction' })).toBeVisible();
    await detail.getByRole('group', { name: 'Confirm lift restriction' }).getByRole('button', { name: 'Confirm' }).click();
    await expect(detail.getByRole('status').filter({ hasText: 'Saved - updating...' })).toBeVisible();
    await expect(detail.locator('.party-state-badge', { hasText: 'Active' })).toBeVisible();
    await expect.poll(async () => (await latestLiftRestrictionRequest(request))?.partyId).toBe('grace-hopper');
    await expect.poll(async () => (await gdprRequestCounts(request)).liftRestriction).toBe(1);

    await detail.getByRole('button', { name: 'Add consent' }).click();
    await expect(detail.getByRole('status').filter({ hasText: 'Saved - updating...' })).toBeVisible();
    await expect.poll(async () => (await latestAddConsentRequest(request))?.partyId).toBe('grace-hopper');
    await expect.poll(async () => (await gdprRequestCounts(request)).addConsent).toBe(1);
    await expect(detail.getByRole('button', { name: 'Revoke consent' })).toBeVisible();
    await detail.getByRole('button', { name: 'Revoke consent' }).click();
    const revokeConfirmation = detail.getByRole('group', { name: 'Confirm revoke consent' });
    await expect(revokeConfirmation).toBeVisible();
    await expect(revokeConfirmation.getByRole('status')).toHaveText('Confirmation opened.');
    await expect(page.getByRole('dialog')).toHaveCount(0);
    await detail.getByRole('button', { name: 'Cancel' }).click();
    await expect(revokeConfirmation).toHaveCount(0);
    await expect.poll(async () => (await latestRevokeConsentRequest(request))?.partyId ?? null).toBe(null);
    await expect.poll(async () => (await gdprRequestCounts(request)).revokeConsent).toBe(0);
    await detail.getByRole('button', { name: 'Revoke consent' }).click();
    await expect(detail.getByRole('group', { name: 'Confirm revoke consent' })).toBeVisible();
    await detail.getByRole('group', { name: 'Confirm revoke consent' }).getByRole('button', { name: 'Confirm' }).click();
    await expect(detail.getByRole('status').filter({ hasText: 'Saved - updating...' })).toBeVisible();
    await expect.poll(async () => (await latestRevokeConsentRequest(request))?.partyId).toBe('grace-hopper');
    await expect.poll(async () => (await gdprRequestCounts(request)).revokeConsent).toBe(1);

    await expect(portalAction(detail, 'Request erasure')).toBeVisible();
    await portalAction(detail, 'Request erasure').click();

    const eraseDialog = page.getByRole('dialog', { name: 'Erase party' });
    const eraseDialogContent = detail.locator('fluent-dialog').filter({ has: eraseDialog });
    await expect(eraseDialogContent).toHaveCount(1);
    await expect(eraseDialog).toBeVisible();
    await expect(eraseDialog).toHaveAttribute('aria-modal', 'true');
    const labelledBy = await eraseDialog.getAttribute('aria-labelledby');
    if (!labelledBy) {
      throw new Error('Erase dialog must be labelled by its accessible title.');
    }
    await expect(page.locator(`#${labelledBy}`)).toHaveText('Erase party');
    await expect(page.getByRole('dialog')).toHaveCount(1);
    await qualifyFrontComposerAssets(page);
    await expect(eraseDialogContent.getByTestId('fc-destructive-dialog')).toHaveCount(1);
    const warning = eraseDialogContent.locator('p[id^="erasure-warning-"], #fc-destructive-dialog-description');
    await expect(warning).toBeVisible();
    await expect(warning).toContainText('irreversible verification');
    const typedConfirmInput = eraseDialogContent.getByRole('textbox', { name: 'Type the selected party display name', exact: true });
    await expect(eraseDialogContent.getByRole('button', { name: 'Cancel', exact: true })).toBeFocused();
    const describedBy = await typedConfirmInput.getAttribute('aria-describedby');
    if (describedBy) {
      await expect(page.locator(`#${describedBy}`)).toContainText('irreversible verification');
    } else {
      // V5 shadow controls can reference a light-DOM warning through ARIA element reflection.
      // Require the actual element relationship as well as its accessible description below.
      const descriptions = await typedConfirmInput.evaluate(element =>
        ((element as Element & { ariaDescribedByElements: Element[] | null }).ariaDescribedByElements ?? [])
          .map(description => ({ id: description.id, text: description.textContent })));
      expect(descriptions).toContainEqual({ id: 'fc-destructive-dialog-description',
        text: 'Erasure destroys protected party data and starts irreversible verification.' });
    }
    await expect(typedConfirmInput).toHaveAccessibleDescription(/irreversible verification/);
    {
      const originalWarning = await warning.textContent();
      const updatedWarning = 'Updated erasure warning: irreversible verification still applies.';
      await warning.evaluate((element, text) => { element.firstChild!.nodeValue = text; }, updatedWarning);
      await expect(typedConfirmInput).toHaveAccessibleDescription(updatedWarning);
      await warning.evaluate((element, text) => { element.textContent = text; }, originalWarning);
      await expect(typedConfirmInput).toHaveAccessibleDescription(/irreversible verification/);
    }
    await expect(eraseDialogContent.getByRole('button', { name: 'Erase' })).toBeDisabled();
    for (const mismatch of ['', ' ', 'Grace hopper', 'Grace Hopper ']) {
      await typedConfirmInput.fill(mismatch);
      await expect(eraseDialogContent.getByRole('button', { name: 'Erase' })).toBeDisabled();
    }
    await expect.poll(async () => (await latestErasureRequest(request))?.partyId ?? null).toBe(null);
    await eraseDialogContent.getByRole('button', { name: 'Cancel' }).click();
    await expect(eraseDialog).toHaveCount(0);
    await expect(portalAction(detail, 'Request erasure')).toBeFocused();
    await expect(page.getByText(/^Grace hopper$/)).toHaveCount(0);
    await expect.poll(async () => (await latestErasureRequest(request))?.partyId ?? null).toBe(null);

    await portalAction(detail, 'Request erasure').click();
    await expect(eraseDialog).toBeVisible();
    await page.keyboard.press('Escape');
    await expect(eraseDialog).toHaveCount(0);
    await expect(portalAction(detail, 'Request erasure')).toBeFocused();
    await expect.poll(async () => (await latestErasureRequest(request))?.partyId ?? null).toBe(null);

    await portalAction(detail, 'Request erasure').click();
    const reopenedEraseDialog = page.getByRole('dialog', { name: 'Erase party' });
    await expect(reopenedEraseDialog).toBeVisible();
    await eraseDialogContent.getByRole('textbox', { name: 'Type the selected party display name', exact: true }).fill('Grace Hopper');
    await expect(eraseDialogContent.getByRole('status').filter({ hasText: 'Erase action enabled.' })).toBeVisible();
    await expect(eraseDialogContent.getByRole('button', { name: 'Erase' })).toBeEnabled();
    const overflow = await page.evaluate(() => document.documentElement.scrollWidth > document.documentElement.clientWidth);
    expect(overflow).toBe(false);
    await eraseDialogContent.getByRole('button', { name: 'Erase' }).click();
    await expect(detail.getByRole('status').filter({ hasText: 'Saved - updating...' })).toBeVisible();
    await expect.poll(async () => (await latestErasureRequest(request))?.partyId).toBe('grace-hopper');
    const erasureRequest = await latestErasureRequest(request);
    expect(JSON.stringify(erasureRequest)).not.toContain('Grace Hopper');
    expect(page.url()).not.toContain('Grace%20Hopper');
    expect(page.url()).not.toContain('Grace+Hopper');
    expect(nativeDialogs).toEqual([]);
    expect(browserVisibleDataRequests).toEqual([]);
  });

  test('direct GDPR route for a missing party renders bounded state with no mutation controls', async ({ page, request }) => {
    await page.goto(`${ADMIN_ROUTE}/missing-party/gdpr`);

    const detail = page.getByLabel('Party detail');
    await expect(detail.getByRole('status').filter({ hasText: 'The selected party is unavailable' })).toBeVisible();
    await expect(detail.getByRole('heading', { name: 'GDPR operations', exact: true })).toHaveCount(0);
    await expectNoGdprMutationControls(detail);
    await expect.poll(async () => (await latestDetailRequest(request))?.partyId).toBe('missing-party');
    await expect(detail.getByText('Ada Lovelace')).toHaveCount(0);
  });

  test('direct GDPR route for an erased party keeps export and records available without PII', async ({ page, request, context }, testInfo) => {
    const nativeDialogs: string[] = [];
    const browserVisibleDataRequests: string[] = [];
    page.on('dialog', async dialog => {
      nativeDialogs.push(dialog.type());
      await dialog.dismiss();
    });
    context.on('request', routeRequest => {
      if (isBrowserVisiblePartiesDataRequest(routeRequest.url())) {
        browserVisibleDataRequests.push(routeRequest.url());
      }
    });

    await qualifyFrontComposerAssets(page, testInfo);
    await page.goto(`${ADMIN_ROUTE}/erased-route/gdpr`);

    const detail = page.getByLabel('Party detail');
    await expect(detail.locator('h3[data-primary-destination="gdpr"]')).toBeFocused();
    await expect(detail.getByRole('status').filter({ hasText: 'The selected party is unavailable' })).toBeVisible();
    await expect(detail.getByText('Erased Route Secret')).toHaveCount(0);
    await expect(detail.getByText('erased-route@example.test')).toHaveCount(0);
    await expect(detail.getByText('ERASED-SECRET-ID')).toHaveCount(0);
    await expect(portalAction(detail, 'Request erasure')).toBeDisabled();
    await expect(detail.getByRole('button', { name: 'Restrict processing' })).toBeDisabled();

    await page.evaluate(() => {
      const transfers: AdminExportObjectUrl[] = [];
      window.__adminExportObjectUrls = transfers;
      const create = URL.createObjectURL.bind(URL);
      const revoke = URL.revokeObjectURL.bind(URL);
      URL.createObjectURL = (blob) => {
        const url = create(blob);
        if (blob instanceof Blob) {
          transfers.push({ url, contentType: blob.type, byteLength: blob.size, revoked: false });
        }
        return url;
      };
      URL.revokeObjectURL = (url) => {
        revoke(url);
        const transfer = transfers.find(item => item.url === url);
        if (transfer) transfer.revoked = true;
      };
    });
    const exportStarted = Date.now();
    const downloadPending = page.waitForEvent('download');
    await portalAction(detail, 'Export party data').click();
    const download = await downloadPending;
    expect(await download.failure()).toBeNull();
    const fileName = download.suggestedFilename();
    expect(fileName).toMatch(/^party-erased-route-\d{8}T\d{6}Z\.json$/);
    const instant = fileName.replace(/^party-erased-route-(\d{4})(\d{2})(\d{2})T(\d{2})(\d{2})(\d{2})Z\.json$/, '$1-$2-$3T$4:$5:$6.000Z');
    const exportedAt = Date.parse(instant);
    expect(new Date(exportedAt).toISOString()).toBe(instant);
    expect(exportedAt).toBeGreaterThanOrEqual(Math.floor(exportStarted / 1000) * 1000);
    expect(exportedAt).toBeLessThanOrEqual(Date.now());
    const downloadedPath = await download.path();
    expect(downloadedPath).not.toBeNull();
    const expectedExport = '{"partyId":"erased-route","tenantId":"test-tenant","status":"Erased","exportedAt":"2026-06-10T10:00:00Z","exportedBy":"consumer-e2e","correlationId":"corr-export-e2e","party":null,"processingRecords":[]}';
    const bytes = await readFile(downloadedPath!);
    expect(bytes).toEqual(Buffer.from(expectedExport, 'utf8'));
    await expect(detail.getByRole('status').filter({ hasText: 'Export prepared' })).toBeVisible();
    const transfers = await page.evaluate(() => window.__adminExportObjectUrls);
    await testInfo.attach('admin-export-download.json', {
      body: JSON.stringify({ fileName, byteLength: bytes.length,
        sha256: createHash('sha256').update(bytes).digest('hex'),
        transfers: transfers.map(({ contentType, byteLength, revoked }) => ({ contentType, byteLength, revoked })),
      }, null, 2),
      contentType: 'application/json',
    });
    expect(transfers).toEqual([{ url: expect.stringMatching(/^blob:/),
      contentType: 'application/json', byteLength: bytes.length, revoked: true }]);
    await expect(detail.getByText(download.suggestedFilename())).toBeVisible();
    await expect(detail.getByText(/party-erased-route-export-.*Z\.json/)).toHaveCount(0);
    await expect.poll(async () => {
      const snapshot = await requestSnapshot(request);
      return snapshot.exportRequests.at(-1)?.partyId ?? null;
    }).toBe('erased-route');
    await expect.poll(async () => (await gdprRequestCounts(request)).export).toBe(1);
    await expect(detail.getByText('Erased Route Secret')).toHaveCount(0);
    await expect(detail.getByText('erased-route@example.test')).toHaveCount(0);
    expect(page.url()).not.toContain('Erased');
    expect(page.url()).not.toContain('erased-route%40example.test');

    await portalAction(detail, 'Processing records').click();
    const records = detail.locator('fluent-accordion-item[data-processing-records="true"]');
    await expect(records).toHaveCount(1);
    await expect(records.getByRole('region', { name: 'Processing activity records', exact: true })).toBeVisible();
    await expect(records.getByText('Party id')).toBeVisible();
    await expect(records.getByText('Tenant id')).toBeVisible();
    await expect(records.getByText('Sequence number')).toBeVisible();
    await expect(records.getByText('Event type')).toBeVisible();
    await expect(records.getByText('Operation category')).toBeVisible();
    await expect(records.getByText('Timestamp')).toBeVisible();
    await expect(records.getByText('Actor id')).toBeVisible();
    await expect(records.getByText('Correlation id')).toBeVisible();
    await expect(records.getByText('Outcome')).toBeVisible();
    await expect(records.getByRole('definition').filter({ hasText: /^erased-route$/ })).toBeVisible();
    await expect(records.getByText('test-tenant')).toBeVisible();
    await expect(records.getByText('admin-e2e')).toBeVisible();
    await expect(records.getByText('corr-gdpr-e2e')).toBeVisible();
    await expect(records.getByText('Completed')).toBeVisible();
    await expect(records.getByText('Bounded GDPR operation record')).toBeVisible();
    await expect.poll(async () => {
      const snapshot = await requestSnapshot(request);
      return snapshot.processingRecordRequests.at(-1)?.partyId ?? null;
    }).toBe('erased-route');
    await expect.poll(async () => (await gdprRequestCounts(request)).processingRecords).toBe(1);

    await page.setViewportSize({ width: 320, height: 900 });
    await page.addStyleTag({ content: 'html { zoom: 2; }' });
    const overflow = await page.evaluate(() => document.documentElement.scrollWidth > document.documentElement.clientWidth);
    expect(overflow).toBe(false);
    expect(nativeDialogs).toEqual([]);
    expect(browserVisibleDataRequests).toEqual([]);
  });

  test('direct GDPR route rejects unsafe scoped ids before fetching party data', async ({ page, request }) => {
    await page.goto(`${ADMIN_ROUTE}/tenant-a%3Aparty%3Asecret/gdpr`);

    const detail = page.getByLabel('Party detail');
    await expect(detail.getByRole('status').filter({ hasText: 'The selected party is unavailable' })).toBeVisible();
    await expectNoGdprMutationControls(detail);
    await expect.poll(async () => (await latestDetailRequest(request))?.partyId ?? null).toBe(null);
    await expect(page.getByText('tenant-a:party:secret')).toHaveCount(0);
  });

  test('detail GDPR action navigates to the party-scoped operations route', async ({ page }, testInfo) => {
    await gotoAdmin(page);

    await page.getByRole('button', { name: 'Ada Lovelace' }).click();
    await page.waitForURL('**/admin/parties/ada-lovelace');
    const detail = page.getByLabel('Party detail');
    const header = detail.locator('fluent-accordion').first().getByRole('button', { name: 'GDPR operations', exact: true });
    await header.click();
    await expect(header).toHaveAttribute('aria-expanded', 'false');
    await expect(detail.locator('.hx-parties-admin__gdpr > h3')).toBeHidden();
    await portalAction(detail, 'GDPR operations').click();
    await expect(header).toHaveAttribute('aria-expanded', 'true');

    await page.waitForURL('**/admin/parties/ada-lovelace/gdpr');
    await expect(page.getByLabel('Party detail').locator('h3[data-primary-destination="gdpr"]')).toHaveText('GDPR operations');
    await expect(page.getByLabel('Party detail').locator('h3[data-primary-destination="gdpr"]')).toBeFocused();
    expect(page.url()).not.toContain('scope');
    expect(page.url()).not.toContain('Ada');

    await page.goBack();
    await page.waitForURL('**/admin/parties/ada-lovelace');
    await header.click();
    await expect(header).toHaveAttribute('aria-expanded', 'false');
    await page.goForward();
    await page.waitForURL('**/admin/parties/ada-lovelace/gdpr');
    await expect(header).toHaveAttribute('aria-expanded', 'true');
    await expect(detail.locator('h3[data-primary-destination="gdpr"]')).toBeFocused();

    await header.click();
    await expect(header).toHaveAttribute('aria-expanded', 'false');
    await portalAction(detail, 'GDPR operations').click();
    await expect(header).toHaveAttribute('aria-expanded', 'true');
    await expect(detail.locator('h3[data-primary-destination="gdpr"]')).toBeFocused();
    await expectNoBlockingAxeViolations(page, { route: `${ADMIN_ROUTE}/ada-lovelace/gdpr`, artifactPath: testInfo.outputPath('axe-admin-gdpr.json') });
  });

  test('admin command panels stay disabled and issue no operation while circuit negotiation is held', async ({ page, request }) => {
    await page.goto(`${ADMIN_ROUTE}/ada-lovelace/gdpr`);
    await expectInteractiveShell(page);
    const detail = page.getByLabel('Party detail');
    await detail.getByRole('textbox', { name: 'Channel id', exact: true }).fill('held-channel');
    await detail.getByRole('textbox', { name: 'Purpose', exact: true }).fill('held-purpose');
    await detail.getByRole('button', { name: 'Add consent', exact: true }).click();
    await expect(detail.getByRole('button', { name: 'Revoke consent', exact: true })).toBeVisible();
    let releaseNegotiation: () => void = () => undefined;
    const negotiationHeld = new Promise<void>((resolve) => { releaseNegotiation = resolve; });
    let heldNegotiations = 0;
    await page.route((url) => url.pathname.endsWith('/_blazor/negotiate'), async (route) => {
      heldNegotiations++;
      await negotiationHeld;
      await route.continue();
    });
    const actions = ['Edit', 'GDPR operations', 'Request erasure', 'Refresh erasure status',
      'Restrict processing', 'Lift restriction', 'Add consent', 'Revoke consent', 'Export party data', 'Processing records'];
    const before = await gdprRequestCounts(request);
    const erasuresBefore = (await requestSnapshot(request)).erasureRequests;
    try {
      await page.goto(`${ADMIN_ROUTE}/ada-lovelace/gdpr`);
      await expect.poll(() => heldNegotiations).toBe(1);
      await expect.poll(() => page.evaluate(() => customElements.get('fluent-button') !== undefined)).toBe(true);
      await expect(page.locator('.fc-shell-root[data-fc-interactive="false"]')).toHaveCount(1);
      for (const name of actions) {
        // Action buttons are Fluent elements; the identically named accordion headings are native buttons.
        const action = detail.locator('fluent-button').filter({ hasText: new RegExp(`^\\s*${name}\\s*$`) });
        await expect(action).toHaveCount(1);
        await expect(action).toBeDisabled();
        await expect(action).toHaveAttribute('aria-disabled', 'true');
        await action.click({ force: true });
      }
      expect(await gdprRequestCounts(request)).toEqual(before);
      expect((await requestSnapshot(request)).erasureRequests).toEqual(erasuresBefore);
      await expect(detail.getByRole('dialog')).toHaveCount(0);
      await expect(detail.getByRole('group', { name: 'Confirm restriction' })).toHaveCount(0);
      await expect(detail.getByRole('group', { name: 'Confirm revoke consent' })).toHaveCount(0);
      expect(new URL(page.url()).pathname).toBe(`${ADMIN_ROUTE}/ada-lovelace/gdpr`);
    } finally {
      releaseNegotiation();
    }
    await expectInteractiveShell(page);
    for (const name of ['Edit', 'Request erasure', 'Restrict processing', 'Revoke consent', 'Export party data', 'Processing records']) {
      await expect(detail.locator('fluent-button').filter({ hasText: new RegExp(`^\\s*${name}\\s*$`) })).toBeEnabled();
    }
    await expect(detail.locator('fluent-button').filter({ hasText: /^\s*Lift restriction\s*$/ })).toBeDisabled();
    await expect(detail.locator('fluent-button').filter({ hasText: /^\s*Add consent\s*$/ })).toBeDisabled();
    expect(heldNegotiations).toBe(1);
    expect(await gdprRequestCounts(request)).toEqual(before);
    expect((await requestSnapshot(request)).erasureRequests).toEqual(erasuresBefore);
    await expect(detail.getByRole('dialog')).toHaveCount(0);
    for (const name of ['Confirm restriction', 'Confirm lift restriction', 'Confirm revoke consent']) {
      await expect(detail.getByRole('group', { name, exact: true })).toHaveCount(0);
    }
    expect(new URL(page.url()).pathname).toBe(`${ADMIN_ROUTE}/ada-lovelace/gdpr`);
  });

  for (const form of NEGOTIATION_HELD_FORMS) {
    test(`the ${form.path} form stays disabled and issues no command or native POST while circuit negotiation is held`, async ({ page, request }) => {
      const documentRequests: string[] = [];
      page.on('request', (outgoing) => {
        if (outgoing.isNavigationRequest() && outgoing.frame() === page.mainFrame()) {
          documentRequests.push(`${outgoing.method()} ${new URL(outgoing.url()).pathname}`);
        }
      });
      let releaseNegotiation: () => void = () => undefined;
      const negotiationHeld = new Promise<void>((resolve) => {
        releaseNegotiation = resolve;
      });
      let heldNegotiations = 0;
      await page.route((url) => url.pathname.endsWith('/_blazor/negotiate'), async (route) => {
        heldNegotiations++;
        await negotiationHeld;
        await route.continue();
      });
      const fieldsets = page.locator('fieldset.hx-party-form__group');
      const controls = [
        page.getByRole('button', { name: form.save, exact: true }),
        page.getByRole('button', { name: 'Cancel', exact: true }),
      ];

      try {
        await page.goto(form.path);
        await expect(page.getByRole('heading', { name: form.heading })).toBeVisible();
        await expect.poll(() => heldNegotiations).toBe(1);
        await expect.poll(() => page.evaluate(() => customElements.get('fluent-button') !== undefined
          && customElements.get('fluent-text-input') !== undefined)).toBe(true);
        await expect(page.locator('.fc-shell-root[data-fc-interactive="false"]')).toHaveCount(1);
        await expect(prerenderedFirstNameInput(page)).toHaveValue(form.firstName);

        await prerenderedFirstNameInput(page).press('Enter');
        await controls[0].click({ force: true });

        // A native submit starts its navigation inside the key press or click, so a POST or reload is already recorded here.
        expect(documentRequests).toEqual([`GET ${form.path}`]);
        await expect(page.locator('.fc-shell-root[data-fc-interactive="true"]')).toHaveCount(0);
        expect(await formCommandCount(request)).toBe(0);
        await expect(fieldsets).toHaveCount(5);
        for (const fieldset of await fieldsets.all()) {
          await expect(fieldset).toHaveAttribute('disabled', '');
        }
        for (const control of controls) {
          await expect(control).toBeDisabled();
        }
        await expect(prerenderedFirstNameInput(page)).toHaveValue(form.firstName);
      } finally {
        releaseNegotiation();
      }

      await expectInteractiveShell(page);
      for (const fieldset of await fieldsets.all()) {
        await expect(fieldset).not.toHaveAttribute('disabled');
      }
      for (const control of controls) {
        await expect(control).toBeEnabled();
      }
      expect(heldNegotiations).toBe(1);
      expect(documentRequests).toEqual([`GET ${form.path}`]);
      expect(await formCommandCount(request)).toBe(0);
      await expect(page.getByRole('textbox', { name: 'First name', exact: true })).toHaveValue(form.firstName);
      // Each field keeps an empty alert region; no submit ran, so no validation feedback was announced.
      await expect(page.getByRole('alert').filter({ hasText: 'Fix the highlighted fields and retry.' })).toHaveCount(0);
      expect(new URL(page.url()).pathname).toBe(form.path);
    });
  }

  test('create form submits and navigates with optimistic status', async ({ page, request }) => {
    await gotoAdmin(page);

    await page.getByRole('button', { name: 'Create party' }).click();
    await page.waitForURL('**/admin/parties/new');
    await expect(page.getByRole('heading', { name: 'Create party' })).toBeVisible();
    await expect(page.getByRole('radiogroup', { name: 'Party type' })).toBeVisible();
    // The form stays disabled until the circuit renders interactively.
    await expectInteractiveShell(page);
    await page.getByRole('textbox', { name: 'First name', exact: true }).fill('Katherine');
    await page.getByRole('textbox', { name: 'Last name', exact: true }).fill('Johnson');
    await chooseOption(page, 'Contact type', 'Email');
    await page.getByRole('textbox', { name: 'Contact value', exact: true }).fill('katherine@example.test');

    await page.getByRole('button', { name: 'Create party' }).click();

    await expect(page.getByText('Saved - updating...')).toBeVisible();
    await expect.poll(async () => {
      const latest = await latestCreateRequest(request);
      return latest?.type ?? null;
    }).toBe('Person');
    const created = await latestCreateRequest(request);
    expect(created?.partyId).toMatch(/^[0-9A-HJKMNP-TV-Z]{26}$/);
    await expect(page).toHaveURL(`${BASE_URL}${ADMIN_ROUTE}/${created?.partyId}`);
  });

  test('edit form uses detail edit action and submits route-authoritative update', async ({ page, request }) => {
    await gotoAdmin(page);

    await page.getByRole('button', { name: 'Ada Lovelace' }).click();
    await page.waitForURL('**/admin/parties/ada-lovelace');
    await page.getByRole('button', { name: 'Edit' }).click();
    await page.waitForURL('**/admin/parties/ada-lovelace/edit');
    await expect(page.getByRole('heading', { name: 'Edit party' })).toBeVisible();
    await expectInteractiveShell(page);
    await expect(page.getByRole('textbox', { name: 'First name', exact: true })).toHaveValue('Ada');
    await page.getByRole('textbox', { name: 'Last name', exact: true }).fill('Byron');

    await page.getByRole('button', { name: 'Save changes' }).click();

    // An existing Current row can clear pending status immediately. The create
    // case checks that status; this case proves accepted routing, not edited-state convergence.
    await expect.poll(async () => (await latestUpdateRequest(request))?.partyId).toBe('ada-lovelace');
    await page.waitForURL('**/admin/parties/ada-lovelace');
    await expect(page.getByLabel('Party detail', { exact: true })).toBeVisible();
  });

  test('validation alert is assertive and preserves entered values', async ({ page }) => {
    await page.goto(`${ADMIN_ROUTE}/new`);
    await expect(page.getByRole('heading', { name: 'Create party' })).toBeVisible();
    await expectInteractiveShell(page);
    await page.getByRole('textbox', { name: 'First name', exact: true }).fill('Katherine');

    await page.getByRole('button', { name: 'Create party' }).click();

    await expect(page.getByRole('alert').filter({ hasText: 'Fix the highlighted fields and retry.' })).toBeVisible();
    await expect(page.getByRole('textbox', { name: 'First name', exact: true })).toHaveValue('Katherine');
  });

  test('gateway validation rejection is announced without losing entered values', async ({ page }) => {
    await page.goto(`${ADMIN_ROUTE}/new`);
    await expect(page.getByRole('heading', { name: 'Create party' })).toBeVisible();
    await expectInteractiveShell(page);
    await page.getByRole('textbox', { name: 'First name', exact: true }).fill('Katherine');
    await page.getByRole('textbox', { name: 'Last name', exact: true }).fill('Reject');

    await page.getByRole('button', { name: 'Create party' }).click();

    await expect(page.getByRole('alert').filter({ hasText: 'Fix the highlighted fields and retry.' })).toBeVisible();
    await expect(page.getByRole('textbox', { name: 'First name', exact: true })).toHaveValue('Katherine');
    await expect(page.getByRole('textbox', { name: 'Last name', exact: true })).toHaveValue('Reject');
    await expect(page).toHaveURL(/\/admin\/parties\/new$/);
    await expect(page.getByText('corr-validation')).toHaveCount(0);
    await expect(page.getByText('PersonDetails.LastName')).toHaveCount(0);
  });

  test('phone and zoom form layout avoids horizontal overflow', async ({ page }) => {
    await page.setViewportSize({ width: 320, height: 640 });
    await page.goto(`${ADMIN_ROUTE}/new`);
    await expect(page.getByRole('heading', { name: 'Create party' })).toBeVisible();

    await page.evaluate(() => {
      document.documentElement.style.zoom = '2';
    });

    await expect(page.getByRole('textbox', { name: 'First name', exact: true })).toBeVisible();
    await expect(page.getByRole('button', { name: 'Create party' })).toBeVisible();
    const overflow = await page.evaluate(() => document.documentElement.scrollWidth > document.documentElement.clientWidth);
    expect(overflow).toBe(false);
  });

  test('phone detail behaves as a full-screen sheet and restores row focus on close', async ({ page }) => {
    await page.setViewportSize({ width: 320, height: 640 });
    await gotoAdmin(page);

    const row = page.getByRole('button', { name: 'Ada Lovelace' });
    await row.click();
    await page.waitForURL('**/admin/parties/ada-lovelace');

    const detail = page.getByLabel('Party detail');
    await expect(detail.getByRole('heading', { name: 'Ada Lovelace' })).toBeVisible();
    await expect(detail.getByRole('heading', { name: 'Ada Lovelace' })).toBeFocused();
    await expect(page.getByRole('button', { name: 'Grace Hopper' })).toHaveCount(0);
    await expect(detail.getByRole('button', { name: 'Back to list' })).toBeVisible();

    const horizontalOverflow = await page.evaluate(() => document.documentElement.scrollWidth > document.documentElement.clientWidth);
    expect(horizontalOverflow).toBe(false);

    await detail.getByRole('button', { name: 'Back to list' }).click();
    await page.waitForURL('**/admin/parties');
    await expect(page.getByRole('button', { name: 'Ada Lovelace' })).toBeVisible();
    await expect(page.getByRole('button', { name: 'Ada Lovelace' })).toBeFocused();
  });

  test('phone detail remains readable under zoom-equivalent narrow emulation', async ({ page }) => {
    await page.setViewportSize({ width: 320, height: 640 });
    await gotoAdmin(page);

    await page.getByRole('button', { name: 'Inactive Labs' }).click();
    await page.waitForURL('**/admin/parties/inactive-labs');

    await page.evaluate(() => {
      document.documentElement.style.zoom = '2';
    });

    const detail = page.getByLabel('Party detail');
    await expect(detail.getByRole('heading', { name: 'Inactive Labs' })).toBeVisible();
    await expect(detail.getByRole('button', { name: 'Back to list' })).toBeVisible();
    await expect(detail.locator('.party-state-badge', { hasText: 'Inactive' })).toBeVisible();

    const overflow = await page.evaluate(() => document.documentElement.scrollWidth > document.documentElement.clientWidth);
    expect(overflow).toBe(false);
  });

  test('phone direct route opens detail without an originating row and closes to search focus', async ({ page, request }) => {
    await page.setViewportSize({ width: 320, height: 640 });

    await page.goto(`${ADMIN_ROUTE}/grace-hopper`);

    const detail = page.getByLabel('Party detail');
    await expect(detail.getByRole('heading', { name: 'Grace Hopper' })).toBeVisible();
    await expect(detail.getByRole('heading', { name: 'Grace Hopper' })).toBeFocused();
    await expect(page.getByRole('button', { name: 'Ada Lovelace' })).toHaveCount(0);
    await expect(detail.getByRole('button', { name: 'Back to list' })).toBeVisible();
    await expect.poll(async () => (await latestDetailRequest(request))?.partyId).toBe('grace-hopper');

    const horizontalOverflow = await page.evaluate(() => document.documentElement.scrollWidth > document.documentElement.clientWidth);
    expect(horizontalOverflow).toBe(false);

    await detail.getByRole('button', { name: 'Back to list' }).click();
    await page.waitForURL('**/admin/parties');
    await expect(page.getByRole('button', { name: 'Ada Lovelace' })).toBeVisible();
    await expect(page.getByRole('searchbox', { name: 'Search parties' })).toBeFocused();
  });
});

const enableAdminFixture = async (context: BrowserContext): Promise<void> => {
  await context.addCookies([
    {
      name: ADMIN_COOKIE,
      value: 'enabled',
      url: BASE_URL,
      sameSite: 'Lax',
    },
  ]);
};

// Before the circuit renders, the upgraded Fluent input has no accessible name yet; target the First name field's input.
const prerenderedFirstNameInput = (page: Page): Locator =>
  page.locator('fluent-text-input[aria-describedby$="-PersonFirstName-error"]').locator('input');

const formCommandCount = async (request: APIRequestContext): Promise<number> => {
  const snapshot = await requestSnapshot(request);
  return snapshot.createRequests.length + snapshot.updateRequests.length;
};

const gotoAdmin = async (page: Page): Promise<void> => {
  await page.goto(ADMIN_ROUTE);
  await expect(page.getByRole('heading', { name: 'Parties' })).toBeVisible();
  await expect(page.getByRole('button', { name: 'Ada Lovelace' })).toBeVisible();
  await expect(page.getByRole('listbox', { name: 'Party type', exact: true, includeHidden: true })).toHaveCount(1);
};

const chooseOption = async (page: Page, label: string, option: string): Promise<void> => {
  const control = page.getByRole('combobox', { name: label, exact: true });
  await control.click();
  await expect(control).toHaveAttribute('aria-controls', /\S/);
  const popupId = await control.getAttribute('aria-controls');
  const popup = page.getByRole('listbox').and(page.locator(`[id=${JSON.stringify(popupId)}]`));
  await expect(popup).toBeVisible();
  await popup.getByRole('option', { name: option, exact: true }).click();
};

const latestSearchRequest = async (request: APIRequestContext): Promise<AdminPortalRequestCapture | undefined> => {
  const snapshot = await requestSnapshot(request);
  return snapshot.searchRequests.at(-1);
};

const latestDetailRequest = async (request: APIRequestContext): Promise<AdminPortalRequestCapture | undefined> => {
  const snapshot = await requestSnapshot(request);
  return snapshot.detailRequests.at(-1);
};

const latestCreateRequest = async (request: APIRequestContext): Promise<AdminPortalRequestCapture | undefined> => {
  const snapshot = await requestSnapshot(request);
  return snapshot.createRequests.at(-1);
};

const latestUpdateRequest = async (request: APIRequestContext): Promise<AdminPortalRequestCapture | undefined> => {
  const snapshot = await requestSnapshot(request);
  return snapshot.updateRequests.at(-1);
};

const latestErasureRequest = async (request: APIRequestContext): Promise<AdminPortalRequestCapture | undefined> => {
  const snapshot = await requestSnapshot(request);
  return snapshot.erasureRequests.at(-1);
};

const latestRestrictionRequest = async (request: APIRequestContext): Promise<AdminPortalRequestCapture | undefined> => {
  const snapshot = await requestSnapshot(request);
  return snapshot.restrictionRequests.at(-1);
};

const latestLiftRestrictionRequest = async (request: APIRequestContext): Promise<AdminPortalRequestCapture | undefined> => {
  const snapshot = await requestSnapshot(request);
  return snapshot.liftRestrictionRequests.at(-1);
};

const latestAddConsentRequest = async (request: APIRequestContext): Promise<AdminPortalRequestCapture | undefined> => {
  const snapshot = await requestSnapshot(request);
  return snapshot.addConsentRequests.at(-1);
};

const latestRevokeConsentRequest = async (request: APIRequestContext): Promise<AdminPortalRequestCapture | undefined> => {
  const snapshot = await requestSnapshot(request);
  return snapshot.revokeConsentRequests.at(-1);
};

const requestSnapshot = async (request: APIRequestContext): Promise<AdminPortalE2eSnapshot> => {
  const response = await request.get(REQUESTS_ROUTE);
  expect(response.ok()).toBe(true);
  return await response.json() as AdminPortalE2eSnapshot;
};

const gdprRequestCounts = async (request: APIRequestContext): Promise<GdprRequestCounts> => {
  const snapshot = await requestSnapshot(request);
  return {
    restriction: snapshot.restrictionRequests.length,
    liftRestriction: snapshot.liftRestrictionRequests.length,
    addConsent: snapshot.addConsentRequests.length,
    revokeConsent: snapshot.revokeConsentRequests.length,
    export: snapshot.exportRequests.length,
    processingRecords: snapshot.processingRecordRequests.length,
  };
};

const isBrowserVisiblePartiesDataRequest = (url: string): boolean => {
  const parsed = new URL(url);
  return parsed.pathname.includes('/api/v1/commands')
    || parsed.pathname.includes('/api/v1/queries');
};

const expectNoGdprMutationControls = async (detail: Locator): Promise<void> => {
  for (const name of [
    'Request erasure',
    'Refresh erasure status',
    'Restrict processing',
    'Lift restriction',
    'Add consent',
    'Revoke consent',
    'Export party data',
    'Processing records',
    'Retry verification',
  ]) {
    await expect(detail.getByRole('button', { name })).toHaveCount(0);
  }
};

interface AdminPortalE2eSnapshot {
  listRequests: AdminPortalRequestCapture[];
  searchRequests: AdminPortalRequestCapture[];
  detailRequests: AdminPortalRequestCapture[];
  createRequests: AdminPortalRequestCapture[];
  updateRequests: AdminPortalRequestCapture[];
  erasureRequests: AdminPortalRequestCapture[];
  restrictionRequests: AdminPortalRequestCapture[];
  liftRestrictionRequests: AdminPortalRequestCapture[];
  addConsentRequests: AdminPortalRequestCapture[];
  revokeConsentRequests: AdminPortalRequestCapture[];
  exportRequests: AdminPortalRequestCapture[];
  processingRecordRequests: AdminPortalRequestCapture[];
}

interface AdminPortalRequestCapture {
  kind: 'list' | 'search' | 'detail' | 'create' | 'update' | 'erasure' | 'restriction' | 'lift-restriction' | 'add-consent' | 'revoke-consent' | 'export' | 'processing-records';
  query: string | null;
  page: number;
  pageSize: number;
  type: string | null;
  active: boolean | null;
  partyId: string | null;
}

interface AdminExportObjectUrl {
  url: string;
  contentType: string;
  byteLength: number;
  revoked: boolean;
}

declare global {
  interface Window {
    __adminExportObjectUrls: AdminExportObjectUrl[];
  }
}

interface GdprRequestCounts {
  restriction: number;
  liftRestriction: number;
  addConsent: number;
  revokeConsent: number;
  export: number;
  processingRecords: number;
}
