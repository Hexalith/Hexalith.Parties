import { expectConsumerNavigationCancelsDownload } from '../helpers/consumer-download-cancellation.js';
import { qualifyFrontComposerAssets } from '../helpers/frontcomposer-assets.js';
import { readFile } from 'node:fs/promises';
import { WCAG_AA_TAGS } from '../../../references/Hexalith.Builds/Tools/e2e/a11y';
import { expectNoBlockingAxeViolations } from '../helpers/a11y.js';
import { expectAccordionFocusClearance } from '../helpers/accordion-focus.js';
import { expectInteractiveShell } from '../helpers/interactive-shell.js';
import { portalAction } from '../helpers/portal-actions.js';
import { expect, test, type APIRequestContext, type BrowserContext, type Locator, type Page } from '../helpers/worker-fixture.js';

const ADMIN_COOKIE = 'parties-admin-e2e';
const CONSUMER_COOKIE = 'parties-consumer-e2e';
const CONSUMER_ERASURE_STATUS_COOKIE = 'parties-consumer-erasure-e2e';
const CONSUMER_PROCESSING_STATE_COOKIE = 'parties-consumer-processing-e2e';
const CONSUMER_FRESHNESS_MODE_COOKIE = 'parties-consumer-freshness-e2e';
const REQUESTS_ROUTE = '/__parties/specimens/admin-portal/requests';
const RESET_ROUTE = '/__parties/specimens/admin-portal/reset';
const CONSUMER_PROFILE_LOAD_GATE_ARM_ROUTE = '/__parties/specimens/admin-portal/consumer-profile-load-gate/arm';
const CONSUMER_PROFILE_LOAD_GATE_RELEASE_ROUTE = '/__parties/specimens/admin-portal/consumer-profile-load-gate/release';
const CONSUMER_PROFILE_SAVE_GATE_ARM_ROUTE = '/__parties/specimens/admin-portal/consumer-profile-save-gate/arm';
const CONSUMER_PROFILE_SAVE_GATE_RELEASE_ROUTE = '/__parties/specimens/admin-portal/consumer-profile-save-gate/release';
const BASE_URL = process.env.BASE_URL ?? 'http://127.0.0.1:5072';

const CONSUMER_ROUTES = [
  { path: '/me', heading: 'My profile', status: 'Up to date' },
  { path: '/me/edit', heading: 'Edit profile', status: 'Up to date' },
  { path: '/me/consent', heading: 'Consent', status: 'Up to date' },
  { path: '/me/privacy', heading: 'Data privacy', status: 'Ready to prepare your export.' },
] as const;

// The un-upgraded consent switch has no box until Fluent's script, loaded through blazor.web.js, defines it,
// so its click event is dispatched directly; the visible prerendered buttons receive real pointer clicks. Those
// buttons are disabled until the circuit renders interactively, so the clicks are forced past actionability.
const PRE_INTERACTIVE_ACTIONS = [
  { path: '/me/edit', heading: 'Edit profile', click: (page: Page) => page.getByRole('button', { name: 'Save changes' }).click({ force: true }) },
  { path: '/me/consent', heading: 'Consent', click: (page: Page) => page.getByRole('switch', { name: 'Marketing emails' }).dispatchEvent('click') },
  { path: '/me/privacy', heading: 'Data privacy', click: (page: Page) => portalAction(page, 'Delete my data').click({ force: true }) },
] as const;

// Holding circuit negotiation lets blazor.web.js define Fluent's elements, so the prerendered controls are live
// custom elements without any Blazor listener. Each must stay disabled: a forced Save click or an Enter key press
// would otherwise submit the edit form natively, and a switch, erasure, export or cancellation click would be lost.
const NEGOTIATION_HELD_ACTIONS: readonly NegotiationHeldAction[] = [
  {
    title: '/me/edit',
    path: '/me/edit',
    heading: 'Edit profile',
    controls: (page: Page) => [page.getByRole('button', { name: 'Save changes' })],
    act: async (page: Page) => {
      await firstNameInput(page).press('Enter');
      await page.getByRole('button', { name: 'Save changes' }).click({ force: true });
    },
  },
  {
    title: '/me/consent',
    path: '/me/consent',
    heading: 'Consent',
    controls: (page: Page) => [
      page.getByRole('switch', { name: 'Marketing emails' }),
      page.getByRole('switch', { name: 'Product updates' }),
    ],
    act: (page: Page) => page.getByRole('switch', { name: 'Marketing emails' }).click({ force: true }),
  },
  {
    title: '/me/privacy',
    path: '/me/privacy',
    heading: 'Data privacy',
    controls: (page: Page) => [portalAction(page, 'Delete my data')],
    act: (page: Page) => portalAction(page, 'Delete my data').click({ force: true }),
  },
  {
    title: '/me/privacy Export my data',
    path: '/me/privacy',
    heading: 'Data privacy',
    controls: (page: Page) => [portalAction(page, 'Export my data')],
    act: (page: Page) => portalAction(page, 'Export my data').click({ force: true }),
  },
  {
    title: '/me/privacy Cancel deletion request',
    path: '/me/privacy',
    heading: 'Data privacy',
    erasureStatus: 'pending',
    controls: (page: Page) => [page.getByRole('button', { name: 'Cancel deletion request', exact: true })],
    act: (page: Page) => page.getByRole('button', { name: 'Cancel deletion request', exact: true }).click({ force: true }),
  },
];

test.describe('Consumer portal route shells', () => {
  test.use({
    locale: 'en-US',
    timezoneId: 'UTC',
  });

  test.beforeEach(async ({ page, request }) => {
    await request.post(RESET_ROUTE);
    await page.setViewportSize({ width: 1280, height: 900 });
  });

  for (const forcedColors of ['none', 'active'] as const) {
    test(`section accordions preserve primary content and keyboard focus at narrow width with forced colors ${forcedColors}`, async ({ context, page }) => {
      await enableConsumerFixture(context);
      await page.setViewportSize({ width: 390, height: 844 });
      await page.emulateMedia({ forcedColors, reducedMotion: 'reduce' });
      for (const route of CONSUMER_ROUTES) {
        await page.goto(route.path);
        await expectInteractiveShell(page);
        const content = page.locator('section.hx-parties-profile');
        await expect(content).toHaveCount(1);
        const accordion = content.locator('fluent-accordion');
        await expect(accordion).toHaveCount(1);
        const firstSection = accordion.locator('fluent-accordion-item').first();
        const header = firstSection.locator('[part="button"]');
        await expect(header).toHaveAttribute('aria-expanded', 'true');
        await header.focus();
        await page.keyboard.press('Space');
        await expect(header).toHaveAttribute('aria-expanded', 'false');
        await expect(header).toBeFocused();
        await page.keyboard.press('Enter');
        await expect(header).toHaveAttribute('aria-expanded', 'true');
        await expect(header).toBeFocused();
        await expect(header).toBeInViewport();
        expect(await content.evaluate(element => element.scrollWidth <= element.clientWidth + 1)).toBe(true);
        if (route.path === '/me/edit') {
          // Save and the consent switches stay disabled, and so unfocusable, until the circuit renders interactively.
          await expectInteractiveShell(page);
          await expectAccordionFocusClearance(page.getByRole('button', { name: 'Save changes', exact: true }));
        } else if (route.path === '/me/consent') {
          await expectInteractiveShell(page);
          await expectAccordionFocusClearance(page.getByRole('switch', { name: 'Marketing emails', exact: true }));
        } else if (route.path === '/me/privacy') {
          // Export stays disabled, and so unfocusable, until the circuit renders interactively.
          await expectInteractiveShell(page);
          await expectAccordionFocusClearance(portalAction(page, 'Export my data'));
        }
      }
    });
  }

  for (const route of CONSUMER_ROUTES) {
    test(`bound Consumer can open ${route.path} without browser-visible gateway calls`, async ({ context, page }, testInfo) => {
      await enableConsumerFixture(context);
      const browserVisibleDataRequests = captureBrowserVisiblePartiesDataRequests(page);

      await page.goto(route.path);

      await expect(page.locator('section.hx-parties-profile')).toHaveAccessibleName(route.heading);
      await expect(page.getByRole('heading', { name: route.heading })).toBeVisible();
      await expect(page.getByRole('status').filter({ hasText: route.status })).toBeVisible();
      if (route.path === '/me') {
        await expect(page.getByRole('main').getByText('Consumer E2E')).toBeVisible();
        await expect(page.getByRole('heading', { name: 'Profile details' })).toBeVisible();
      } else if (route.path === '/me/edit') {
        await expect(page.getByRole('main').getByText('Consumer E2E')).toBeVisible();
        await expect(page.getByRole('group', { name: 'Editable details' })).toBeVisible();
        await expect(page.getByRole('button', { name: 'Save changes' })).toBeVisible();
      } else if (route.path === '/me/consent') {
        await expect(page.getByRole('heading', { name: 'Things you control' })).toBeVisible();
        await expect(page.getByRole('heading', { name: 'Things we keep to run your account' })).toBeVisible();
        await expect(page.getByRole('switch', { name: 'Marketing emails' })).toHaveAttribute('aria-checked', 'false');
        await expect(page.getByRole('link', { name: 'contact us', exact: true })).toBeVisible();
      } else {
        await expect(page.getByRole('heading', { name: 'Export my data' })).toBeVisible();
        await expect(page.getByRole('heading', { name: 'What we process about you' })).toBeVisible();
        await expect(page.getByRole('heading', { name: 'Delete my data' })).toBeVisible();
        await expect(page.getByText('right to erasure')).toBeVisible();
        await expect(page.getByText('Machine-readable JSON')).toBeVisible();
        await expect(page.getByRole('link', { name: 'Manage all consent' })).toHaveAttribute('href', '/me/consent');
        await expect(portalAction(page, 'Export my data')).toBeVisible();
        await expect(portalAction(page, 'Delete my data')).toBeVisible();
        await expect(page.getByText('under one minute')).toHaveCount(0);
      }
      await expectNoBlockingAxeViolations(page, { route: route.path, artifactPath: testInfo.outputPath('axe-consumer-route.json') });
      expect(new URL(page.url()).pathname).toBe(route.path);
      expect(browserVisibleDataRequests).toEqual([]);
    });
  }

  for (const route of CONSUMER_ROUTES) {
    test(`unauthenticated ${route.path} challenges sign-in with the return URL preserved`, async ({ page }) => {
      const browserVisibleDataRequests = captureBrowserVisiblePartiesDataRequests(page);

      await page.goto(route.path);
      await page.waitForURL((url) =>
        url.pathname === '/authentication/challenge'
        && url.searchParams.get('returnUrl') === route.path);

      const challengeUrl = new URL(page.url());
      expect(challengeUrl.pathname).toBe('/authentication/challenge');
      expect(challengeUrl.searchParams.get('returnUrl')).toBe(route.path);
      await expect(page.getByRole('heading', { name: route.heading })).toHaveCount(0);
      expect(browserVisibleDataRequests).toEqual([]);
    });
  }

  test('Admin-only user cannot open /me/consent or see Consumer consent data', async ({ context, page, request }) => {
    await enableAdminFixture(context);
    const browserVisibleDataRequests = captureBrowserVisiblePartiesDataRequests(page);

    await page.goto('/me/consent');

    await expect(page.getByRole('heading', { name: 'Forbidden' })).toBeVisible();
    await expect(page.getByText('You are not authorized to view this area.')).toBeVisible();
    await expect(page.getByRole('heading', { name: 'Consent' })).toHaveCount(0);
    await expect(page.getByRole('switch')).toHaveCount(0);
    await expect.poll(async () => (await gdprRequestCounts(request)).addConsent).toBe(0);
    await expect.poll(async () => (await gdprRequestCounts(request)).revokeConsent).toBe(0);
    expect(browserVisibleDataRequests).toEqual([]);
  });

  test('Admin-only user cannot open /me/privacy or see Consumer export data', async ({ context, page, request }) => {
    await enableAdminFixture(context);
    const browserVisibleDataRequests = captureBrowserVisiblePartiesDataRequests(page);

    await page.goto('/me/privacy');

    await expect(page.getByRole('heading', { name: 'Forbidden' })).toBeVisible();
    await expect(page.getByText('You are not authorized to view this area.')).toBeVisible();
    await expect(page.getByRole('heading', { name: 'Data privacy' })).toHaveCount(0);
    await expect(portalAction(page, 'Export my data')).toHaveCount(0);
    await expect(portalAction(page, 'Delete my data')).toHaveCount(0);
    await expect.poll(async () => (await gdprRequestCounts(request)).exportData).toBe(0);
    await expect.poll(async () => (await gdprRequestCounts(request)).erasure).toBe(0);
    await expect.poll(async () => (await gdprRequestCounts(request)).cancelErasure).toBe(0);
    expect(browserVisibleDataRequests).toEqual([]);
  });

  for (const site of PRE_INTERACTIVE_ACTIONS) {
    test(`a pre-interactive ${site.path} click issues no command while blazor.web.js is held`, async ({ context, page, request }) => {
      await enableConsumerFixture(context);
      const browserVisibleDataRequests = captureBrowserVisiblePartiesDataRequests(page);
      let releaseScript: () => void = () => undefined;
      const scriptHeld = new Promise<void>((resolve) => {
        releaseScript = resolve;
      });
      let heldScriptRequests = 0;
      await page.route('**/_framework/blazor.web.js', async (route) => {
        heldScriptRequests++;
        await scriptHeld;
        await route.continue();
      });

      try {
        // The parser-blocking script never arrives, so wait for the prerendered markup instead of the load event.
        await page.goto(site.path, { waitUntil: 'commit' });
        await expect(page.getByRole('heading', { name: site.heading })).toBeVisible();
        await expect.poll(() => heldScriptRequests).toBe(1);
        await expect(page.locator('.fc-shell-root[data-fc-interactive="false"]')).toHaveCount(1);
        await site.click(page);
        await expect(page.locator('.fc-shell-root[data-fc-interactive="true"]')).toHaveCount(0);
        expect(await domainCommandCount(request)).toBe(0);
      } finally {
        releaseScript();
      }

      // No Blazor listener existed when the click fired. Once interactive, no command has arrived, and the single
      // blazor.web.js request shows the click did not submit the form natively and reload the page.
      await expectInteractiveShell(page);
      expect(heldScriptRequests).toBe(1);
      expect(await domainCommandCount(request)).toBe(0);
      await expect(page.getByRole('dialog')).toHaveCount(0);
      await expect(page.locator('.hx-parties-profile').getByRole('status').filter({ hasText: /Saved|Deletion requested/ })).toHaveCount(0);
      expect(new URL(page.url()).pathname).toBe(site.path);
      expect(browserVisibleDataRequests).toEqual([]);
    });
  }

  for (const site of NEGOTIATION_HELD_ACTIONS) {
    test(`a ${site.title} control stays disabled and issues no command or native POST while circuit negotiation is held`, async ({ context, page, request }) => {
      await enableConsumerFixture(context);
      if (site.erasureStatus) {
        await enableConsumerErasureStatusFixture(context, site.erasureStatus);
      }
      const browserVisibleDataRequests = captureBrowserVisiblePartiesDataRequests(page);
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

      try {
        await page.goto(site.path);
        await expect(page.getByRole('heading', { name: site.heading })).toBeVisible();
        await expect.poll(() => heldNegotiations).toBe(1);
        await expect.poll(() => page.evaluate(() => customElements.get('fluent-button') !== undefined
          && customElements.get('fluent-switch') !== undefined)).toBe(true);
        await expect(page.locator('.fc-shell-root[data-fc-interactive="false"]')).toHaveCount(1);
        if (site.path === '/me/edit') {
          await expect(firstNameInput(page)).toHaveValue('Consumer');
        }

        await site.act(page);

        // A native submit starts its navigation inside the click, so a POST or reload is already recorded here.
        expect(documentRequests).toEqual([`GET ${site.path}`]);
        await expect(page.locator('.fc-shell-root[data-fc-interactive="true"]')).toHaveCount(0);
        expect(await domainCommandCount(request)).toBe(0);
        if (site.path === '/me/edit') {
          await expect(page.getByRole('group', { name: 'Editable details' })).toHaveAttribute('disabled', '');
        }
        for (const control of site.controls(page)) {
          await expect(control).toBeDisabled();
        }
      } finally {
        releaseNegotiation();
      }

      await expectInteractiveShell(page);
      for (const control of site.controls(page)) {
        await expect(control).toBeEnabled();
      }
      expect(heldNegotiations).toBe(1);
      expect(documentRequests).toEqual([`GET ${site.path}`]);
      expect(await domainCommandCount(request)).toBe(0);
      await expect(page.getByRole('dialog')).toHaveCount(0);
      if (site.erasureStatus === 'pending') {
        // The pending request is untouched: it still offers cancellation and was not cancelled.
        await expect(page.getByRole('status').filter({ hasText: 'You can cancel until deletion begins' })).toBeVisible();
        await expect(page.getByText('Deletion request cancelled.')).toHaveCount(0);
      } else {
        await expect(page.locator('.hx-parties-profile').getByRole('status').filter({ hasText: /Saved|Deletion requested/ })).toHaveCount(0);
      }
      if (site.title === '/me/privacy Export my data') {
        await expect(page.getByRole('status').filter({ hasText: 'Ready to prepare your export.' })).toBeVisible();
        await expect(page.getByRole('button', { name: 'Download JSON' })).toHaveCount(0);
      }
      if (site.path === '/me/edit') {
        await expect(page.getByRole('group', { name: 'Editable details' })).not.toHaveAttribute('disabled');
        await expect(firstNameInput(page)).toHaveValue('Consumer');
      } else if (site.path === '/me/consent') {
        await expect(page.getByRole('switch', { name: 'Marketing emails' })).toHaveAttribute('aria-checked', 'false');
      }
      expect(new URL(page.url()).pathname).toBe(site.path);
      expect(browserVisibleDataRequests).toEqual([]);
    });
  }

  test('bound Consumer preserves one polite live region through loading, ready, saving, and saved', async ({ context, page, request }) => {
    await enableConsumerFixture(context);
    const browserVisibleDataRequests = captureBrowserVisiblePartiesDataRequests(page);

    const armResponse = await request.post(CONSUMER_PROFILE_LOAD_GATE_ARM_ROUTE);
    expect(armResponse.ok()).toBe(true);

    let liveRegion: Awaited<ReturnType<typeof observeProfileLiveRegion>> | undefined;
    try {
      await page.goto('/me/edit');
      await expect(page.getByRole('heading', { name: 'Edit profile' })).toBeVisible();
      await expectInteractiveShell(page);

      const freshness = page.locator('.hx-parties-profile__freshness');
      const freshnessDot = page.locator('.hx-parties-profile__freshness-dot');
      await expect(page.locator('section.hx-parties-profile__skeleton[aria-busy="true"]')).toBeVisible();
      await expect(page.locator('.hx-parties-profile [role="status"][aria-live="polite"]')).toHaveText('Loading editable profile details');
      await expect(freshness).not.toHaveClass(/hx-parties-profile__freshness--(current|last-known)/);
      await expect(freshnessDot).toBeHidden();
      await expect(freshnessDot).toHaveAttribute('aria-hidden', 'true');
      await expect(freshnessDot).not.toHaveAttribute('role');
      await expect(freshnessDot).not.toHaveAttribute('aria-live');

      liveRegion = await observeProfileLiveRegion(page);
      await expect(liveRegion.status).toHaveText('Loading editable profile details');

      const releaseResponse = await request.post(CONSUMER_PROFILE_LOAD_GATE_RELEASE_ROUTE);
      expect(releaseResponse.ok()).toBe(true);

      await expect(liveRegion.status).toHaveText('Up to date');
      await expect(page.locator('section.hx-parties-profile__skeleton')).toHaveCount(0);
      await expect(freshness).toHaveClass(/hx-parties-profile__freshness--current/);
      await expect(freshness).not.toHaveClass(/hx-parties-profile__freshness--last-known/);
      await expect(freshnessDot).toBeVisible();
      await expect(freshnessDot).toHaveAttribute('aria-hidden', 'true');
      await expect(page.getByRole('textbox', { name: 'First name', exact: true })).toHaveValue('Consumer');
      await expect(page.getByRole('textbox', { name: 'Last name', exact: true })).toHaveValue('Consumer');
      await liveRegion.expectPreserved();

      const saveArmResponse = await request.post(CONSUMER_PROFILE_SAVE_GATE_ARM_ROUTE);
      expect(saveArmResponse.ok()).toBe(true);

      await page.getByRole('textbox', { name: 'First name', exact: true }).fill('Updated');
      await page.getByRole('button', { name: 'Save changes' }).click();

      await expect.poll(async () => (await latestUpdateRequest(request))?.partyId ?? null).toBe('party-bound-001');
      await expect(liveRegion.status).toHaveText('Saving...');
      await expect(page.locator('.hx-parties-profile').getByRole('status')).toHaveCount(1);
      await expect(freshnessDot).toBeHidden();
      await liveRegion.expectPreserved();

      const saveReleaseResponse = await request.post(CONSUMER_PROFILE_SAVE_GATE_RELEASE_ROUTE);
      expect(saveReleaseResponse.ok()).toBe(true);
      await expect(page.locator('.hx-parties-profile').getByRole('status')).toHaveCount(1);
      await expect(liveRegion.status).toHaveText('Saved');
      await expect(freshness).not.toHaveClass(/hx-parties-profile__freshness--(current|last-known)/);
      await expect(freshnessDot).toBeHidden();
      await liveRegion.expectPreserved();
      await liveRegion.expectTextSequence('Up to date', 'Saving...', 'Saved');
      await expect(page.getByRole('textbox', { name: 'First name', exact: true })).toHaveValue('Updated');
      await expect(page.getByText('Updated Consumer')).toBeVisible();
      expect(new URL(page.url()).pathname).toBe('/me/edit');
      expect(browserVisibleDataRequests).toEqual([]);
    } finally {
      await request.post(CONSUMER_PROFILE_SAVE_GATE_RELEASE_ROUTE).catch(() => undefined);
      await request.post(CONSUMER_PROFILE_LOAD_GATE_RELEASE_ROUTE).catch(() => undefined);
      if (liveRegion) {
        await liveRegion.dispose();
      }
    }
  });

  const freshnessVariants = [
    { mode: 'current', variant: 'current', label: 'Up to date' },
    { mode: 'stale', variant: 'last-known', label: 'Showing what we last knew - refreshing' },
  ] as const;

  for (const { mode, variant, label } of freshnessVariants) {
    test(`bound Consumer freshness dots render ${variant} in normal and forced colors`, async ({ context, page }) => {
      await enableConsumerFixture(context);
      if (mode === 'stale') {
        await context.addCookies([{
          name: CONSUMER_FRESHNESS_MODE_COOKIE,
          value: mode,
          url: BASE_URL,
          sameSite: 'Lax',
        }]);
      }

      for (const path of ['/me', '/me/edit']) {
        await page.emulateMedia({ forcedColors: 'none' });
        await page.goto(path);
        await expectInteractiveShell(page);
        const freshness = page.locator(`.hx-parties-profile__freshness--${variant}`);
        const dot = freshness.locator('.hx-parties-profile__freshness-dot');
        await expect(freshness).toHaveCount(1);
        const liveRegion = await observeProfileLiveRegion(page);

        try {
          await expect(liveRegion.status).toHaveText(label);
          await expect(dot).toBeVisible();
          await expect(dot).toHaveAttribute('aria-hidden', 'true');
          await expect(dot).not.toHaveAttribute('role');
          await expect(dot).not.toHaveAttribute('aria-live');
          const normalPaint = await dot.evaluate((element, mode) => {
            const reference = document.createElement('span');
            const statusToken = mode === 'current' ? 'Success' : 'Warning';
            reference.style.backgroundColor = `var(--colorStatus${statusToken}Background1, Canvas)`;
            reference.style.color = `var(--colorStatus${statusToken}Foreground1, CanvasText)`;
            element.after(reference);

            const expected = getComputedStyle(reference);
            const actual = getComputedStyle(element);
            const paint = {
              backgroundColor: actual.backgroundColor,
              borderColor: actual.borderColor,
              borderStyle: actual.borderStyle,
              borderWidth: parseFloat(actual.borderWidth),
              expectedBackgroundColor: expected.backgroundColor,
              expectedBorderColor: expected.color,
            };
            reference.remove();
            return paint;
          }, mode);
          expect(normalPaint.backgroundColor).not.toMatch(/^rgba\([^)]*, 0\)$/);
          expect(normalPaint.backgroundColor).toBe(normalPaint.expectedBackgroundColor);
          expect(normalPaint.borderColor).toBe(normalPaint.expectedBorderColor);
          expect(normalPaint.borderStyle).toBe('solid');
          expect(normalPaint.borderWidth).toBeGreaterThan(0);

          await page.emulateMedia({ forcedColors: 'active' });
          await expect(dot).toBeVisible();
          const colors = await dot.evaluate((element) => {
            const reference = document.createElement('span');
            reference.style.color = 'CanvasText';
            reference.style.forcedColorAdjust = 'none';
            document.body.append(reference);
            const canvasText = getComputedStyle(reference).color;
            reference.remove();

            const style = getComputedStyle(element);
            return {
              forcedColors: matchMedia('(forced-colors: active)').matches,
              backgroundColor: style.backgroundColor,
              borderColor: style.borderColor,
              canvasText,
            };
          });
          expect(colors.forcedColors).toBe(true);
          expect(colors.backgroundColor).toBe(colors.canvasText);
          expect(colors.borderColor).toBe(colors.canvasText);
          await expect(liveRegion.status).toHaveText(label);
          await liveRegion.expectPreserved();
        } finally {
          await liveRegion.dispose();
        }
      }
    });
  }

  test('bound Consumer saves editable profile details through the self-scoped command path', async ({ context, page, request }) => {
    await enableConsumerFixture(context);
    const browserVisibleDataRequests = captureBrowserVisiblePartiesDataRequests(page);

    await page.goto('/me/edit');
    await expect(page.getByRole('heading', { name: 'Edit profile' })).toBeVisible();
    await expect(page.getByRole('textbox', { name: 'First name', exact: true })).toHaveValue('Consumer');
    await expect(page.getByRole('textbox', { name: 'Last name', exact: true })).toHaveValue('Consumer');
    await expectInteractiveShell(page);

    const liveRegion = await observeProfileLiveRegion(page);
    try {
      const freshness = page.locator('.hx-parties-profile__freshness');
      const freshnessDot = page.locator('.hx-parties-profile__freshness-dot');
      await expect(liveRegion.status).toContainText('Up to date');
      await expect(freshness).toHaveClass(/hx-parties-profile__freshness--current/);
      await expect(freshnessDot).toBeVisible();
      await expect(freshnessDot).toHaveAttribute('aria-hidden', 'true');

      await page.getByRole('textbox', { name: 'First name', exact: true }).fill('Updated');
      await page.getByRole('button', { name: 'Save changes' }).click();

      await expect.poll(async () => (await latestUpdateRequest(request))?.partyId ?? null).toBe('party-bound-001');
      await expect(page.locator('.hx-parties-profile').getByRole('status')).toHaveCount(1);
      await expect(page.locator('.hx-parties-profile').getByRole('status')).toContainText('Saved');
      await expect(freshness).not.toHaveClass(/hx-parties-profile__freshness--(current|last-known)/);
      await expect(freshnessDot).toBeHidden();
      await liveRegion.expectPreserved();
      await expect(page.getByRole('textbox', { name: 'First name', exact: true })).toHaveValue('Updated');
      await expect(page.getByText('Updated Consumer')).toBeVisible();
      expect(new URL(page.url()).pathname).toBe('/me/edit');
      expect(browserVisibleDataRequests).toEqual([]);
    } finally {
      await liveRegion.dispose();
    }
  });

  test('bound Consumer validation preserves typed values and does not issue a command', async ({ context, page, request }) => {
    await enableConsumerFixture(context);
    const browserVisibleDataRequests = captureBrowserVisiblePartiesDataRequests(page);

    await page.goto('/me/edit');
    await expect(page.getByRole('heading', { name: 'Edit profile' })).toBeVisible();
    await expectInteractiveShell(page);
    const liveRegion = await observeProfileLiveRegion(page);
    try {
      const freshness = page.locator('.hx-parties-profile__freshness');
      const freshnessDot = page.locator('.hx-parties-profile__freshness-dot');
      await expect(liveRegion.status).toContainText('Up to date');
      await expect(freshness).toHaveClass(/hx-parties-profile__freshness--current/);
      await expect(freshnessDot).toBeVisible();
      await page.getByRole('textbox', { name: 'First name', exact: true }).fill('Typed');
      await page.getByRole('textbox', { name: 'Last name', exact: true }).fill('');

      await page.getByRole('button', { name: 'Save changes' }).click();

      await expect(page.getByRole('alert').filter({ hasText: 'Check the highlighted fields and try again.' })).toBeVisible();
      await liveRegion.expectPreserved();
      await expect(liveRegion.status).toContainText('Up to date');
      await expect(freshness).toHaveClass(/hx-parties-profile__freshness--current/);
      await expect(freshnessDot).toBeVisible();
      await expect(page.getByRole('textbox', { name: 'First name', exact: true })).toHaveValue('Typed');
      await expect(page.getByRole('textbox', { name: 'Last name', exact: true })).toHaveValue('');
      expect(await latestUpdateRequest(request)).toBeUndefined();
      await expect(page.getByText('Saving...')).toHaveCount(0);
      await expect(page.getByText('Saved - updating')).toHaveCount(0);
      expect(browserVisibleDataRequests).toEqual([]);
    } finally {
      await liveRegion.dispose();
    }
  });

  test('bound Consumer consent surface exposes semantic switches and honest lawful-basis split', async ({ context, page }) => {
    await enableConsumerFixture(context);
    const browserVisibleDataRequests = captureBrowserVisiblePartiesDataRequests(page);

    await page.goto('/me/consent');

    await expect(page.getByRole('heading', { name: 'Things you control' })).toBeVisible();
    await expect(page.getByRole('heading', { name: 'Things we keep to run your account' })).toBeVisible();
    await expect(page.getByRole('switch')).toHaveCount(2);
    await expectConsentSwitchDescription(page.getByRole('switch', { name: 'Marketing emails' }), [
      'Messages about offers and campaigns.',
      'Lawful basis: consent.',
    ]);
    await expectConsentSwitchDescription(page.getByRole('switch', { name: 'Product updates' }), [
      'Messages about new or changed product features.',
      'Lawful basis: consent.',
    ]);
    await expect(page.getByText('Lawful basis: contract.')).toBeVisible();
    await expect(page.getByText('Lawful basis: legal obligation.')).toBeVisible();
    await expect(page.getByText('Lawful basis: legitimate interest.')).toBeVisible();
    await expect(page.getByRole('button', { name: 'Object (Art. 21)' })).toHaveCount(0);
    await expect(page.getByRole('button', { name: 'Withdraw consent' })).toHaveCount(0);
    await expect(page.getByText('consumer@example.test')).toHaveCount(0);
    expect(browserVisibleDataRequests).toEqual([]);
  });

  for (const colorScheme of ['light', 'dark'] as const) {
    test(`bound Consumer can Tab to the Article 21 contact link and open the configured destination in ${colorScheme} mode`, async ({ context, page }) => {
      await enableConsumerFixture(context);
      await page.emulateMedia({ colorScheme });
      await page.goto('/me/consent');
      await expectInteractiveShell(page);

      const destination = new URL('/__parties/specimens/consumer-portal/privacy-contact', BASE_URL).href;
      const objection = page.getByText("You can object to this use — contact us and we'll review it. We'll reply within a month.", { exact: true });
      const contact = objection.getByRole('link', { name: 'contact us', exact: true });
      await expect(contact).toHaveAttribute('href', destination);
      await expectNoBlockingAxeViolations(page, {
        route: `/me/consent (${colorScheme} objection link)`,
        tags: [...WCAG_AA_TAGS],
        include: ['.hx-parties-consent__readonly'],
      });

      await page.getByRole('button', { name: 'Things we keep to run your account' }).focus();
      await page.keyboard.press('Tab');
      await expect(contact).toBeFocused();
      await page.keyboard.press('Enter');

      await expect(page).toHaveURL(destination);
      await expect(page.getByText('Privacy contact fixture', { exact: true })).toBeVisible();
    });
  }

  test('bound Consumer grants and withdraws consent through the self-scoped command path', async ({ context, page, request }) => {
    await enableConsumerFixture(context);
    const browserVisibleDataRequests = captureBrowserVisiblePartiesDataRequests(page);

    await page.goto('/me/consent');
    const marketing = page.getByRole('switch', { name: 'Marketing emails' });
    await expect(marketing).toHaveAttribute('aria-checked', 'false');
    await expectInteractiveShell(page);

    await marketing.click();

    await expect.poll(async () => (await latestAddConsentRequest(request))?.partyId ?? null).toBe('party-bound-001');
    await expect(page.locator('.hx-parties-profile').getByRole('status')).toHaveCount(1);
    await expect(page.locator('.hx-parties-profile').getByRole('status')).toContainText('Saved');
    await expect(marketing).toHaveAttribute('aria-checked', 'true');
    await expect(page.getByText('consumer@example.test')).toHaveCount(0);

    await marketing.click();

    await expect.poll(async () => (await latestRevokeConsentRequest(request))?.partyId ?? null).toBe('party-bound-001');
    await expect(page.locator('.hx-parties-profile').getByRole('status')).toHaveCount(1);
    await expect(page.locator('.hx-parties-profile').getByRole('status')).toContainText('Saved');
    await expect(marketing).toHaveAttribute('aria-checked', 'false');
    await expect.poll(async () => await gdprRequestCounts(request)).toEqual({
      addConsent: 1,
      revokeConsent: 1,
      exportData: 0,
      erasure: 0,
      cancelErasure: 0,
    });
    expect(new URL(page.url()).pathname).toBe('/me/consent');
    expect(browserVisibleDataRequests).toEqual([]);
  });

  test('bound Consumer exports own data through the self-scoped path', async ({ context, page, request }, testInfo) => {
    await qualifyFrontComposerAssets(page, testInfo);
    await enableConsumerFixture(context);
    const browserVisibleDataRequests = captureBrowserVisiblePartiesDataRequests(page);

    await page.goto('/me/privacy');


    await expect(page.getByRole('heading', { name: 'Export my data' })).toBeVisible();
    await expect(page.getByText('Machine-readable JSON')).toBeVisible();
    await expectInteractiveShell(page);
    await portalAction(page, 'Export my data').click();

    await expect(page.getByRole('status').filter({ hasText: 'Your JSON export is ready.' })).toContainText('Your JSON export is ready.');
    await expect.poll(async () => (await latestExportRequest(request))?.partyId ?? null).toBe('party-bound-001');
    await expect(page.getByText('Preparing your export - this can take a little while.')).toHaveCount(0);
    await expect(page.getByText('under one minute')).toHaveCount(0);
    await expect(page.getByText('party-bound-001')).toHaveCount(0);
    await page.evaluate(() => {
      const urls: { url: string; revoked: boolean }[] = [];
      (window as Window & { __consumerExportUrls?: typeof urls }).__consumerExportUrls = urls;
      const create = URL.createObjectURL.bind(URL);
      const revoke = URL.revokeObjectURL.bind(URL);
      URL.createObjectURL = blob => {
        const url = create(blob);
        urls.push({ url, revoked: false });
        return url;
      };
      URL.revokeObjectURL = url => {
        revoke(url);
        const transfer = urls.find(item => item.url === url);
        if (transfer) transfer.revoked = true;
      };
      // The registered shared path must execute even though the retained helper is available.
      window.HexalithPartiesConsumerPortal!.downloadJson = async () => { throw new Error('local fallback executed'); };
    });
    const expectedExport = '{"partyId":"party-bound-001","tenantId":"test-tenant","status":"Erased","exportedAt":"2026-06-10T10:00:00Z","exportedBy":"consumer-e2e","correlationId":"corr-export-e2e","party":null,"processingRecords":[]}';
    for (let attempt = 0; attempt < 2; attempt++) {
      const pendingDownload = page.waitForEvent('download');
      await page.getByRole('button', { name: 'Download JSON' }).click();
      const download = await pendingDownload;
      expect(await download.failure()).toBeNull();
      expect(download.suggestedFilename()).toMatch(/^my-data-export-[0-9TZ]+\.json$/);
      const downloadedPath = await download.path();
      expect(downloadedPath).not.toBeNull();
      expect(await readFile(downloadedPath!)).toEqual(Buffer.from(expectedExport, 'utf8'));
    }
    await expect.poll(() => page.evaluate(() => {
      const urls = (window as Window & { __consumerExportUrls?: { revoked: boolean }[] }).__consumerExportUrls ?? [];
      return { transfers: urls.length, revoked: urls.filter(item => item.revoked).length };
    })).toEqual({ transfers: 2, revoked: 2 });
    await expect(page.locator('a[download]')).toHaveCount(0);
    await expect(page.getByRole('alert')).toHaveCount(0);
    await expect.poll(async () => (await gdprRequestCounts(request)).exportData).toBe(1);
    expect(new URL(page.url()).pathname).toBe('/me/privacy');
    expect(browserVisibleDataRequests).toEqual([]);
  });

  test('bound Consumer navigation cancels an active shared download without late feedback or browser resources', async ({ context, page }, testInfo) => {
    await qualifyFrontComposerAssets(page, testInfo);
    await enableConsumerFixture(context);
    await expectConsumerNavigationCancelsDownload(page);
  });

  test('bound Consumer sees processing summary through the self-scoped path', async ({ context, page, request }) => {
    await enableConsumerFixture(context);
    const browserVisibleDataRequests = captureBrowserVisiblePartiesDataRequests(page);

    await page.goto('/me/privacy');

    await expect(page.getByRole('heading', { name: 'What we process about you' })).toBeVisible();
    await expect(page.getByText('Bounded GDPR operation record')).toBeVisible();
    await expect(page.getByText('Data read')).toBeVisible();
    await expect(page.getByText('Completed')).toBeVisible();
    await expect(page.getByRole('status').filter({ hasText: 'Processing summary is current.' })).toBeVisible();
    await expect.poll(async () => (await latestProcessingRecordRequest(request))?.partyId ?? null).toBe('party-bound-001');
    await expect(page.getByText('party-bound-001')).toHaveCount(0);
    await expect(page.getByText('test-tenant')).toHaveCount(0);
    await expect(page.getByText('admin-e2e')).toHaveCount(0);
    await expect(page.getByText('corr-gdpr-e2e')).toHaveCount(0);

    await page.getByRole('link', { name: 'Manage all consent' }).click();

    await expect(page.getByRole('heading', { name: 'Consent' })).toBeVisible();
    expect(new URL(page.url()).pathname).toBe('/me/consent');
    expect(browserVisibleDataRequests).toEqual([]);
  });

  test('bound Consumer sees bounded empty processing state with privacy actions still usable', async ({ context, page, request }) => {
    await enableConsumerFixture(context);
    await enableConsumerProcessingStateFixture(context, 'empty');
    const browserVisibleDataRequests = captureBrowserVisiblePartiesDataRequests(page);

    await page.goto('/me/privacy');

    await expect(page.getByRole('heading', { name: 'What we process about you' })).toBeVisible();
    await expect(page.getByRole('status').filter({ hasText: 'No processing records are available to show right now.' })).toBeVisible();
    await expect(page.getByText('Bounded GDPR operation record')).toHaveCount(0);
    await expect(page.getByRole('heading', { name: 'Export my data' })).toBeVisible();
    await expect(page.getByRole('heading', { name: 'Delete my data' })).toBeVisible();
    await expect(portalAction(page, 'Export my data')).toBeVisible();
    await expect(portalAction(page, 'Delete my data')).toBeVisible();
    await expect(page.getByRole('link', { name: 'Manage all consent' })).toHaveAttribute('href', '/me/consent');
    await expect.poll(async () => (await latestProcessingRecordRequest(request))?.partyId ?? null).toBe('party-bound-001');
    await expect(page.getByText('party-bound-001')).toHaveCount(0);
    await expect(page.getByText('test-tenant')).toHaveCount(0);
    expect(new URL(page.url()).pathname).toBe('/me/privacy');
    expect(browserVisibleDataRequests).toEqual([]);
  });

  test('bound Consumer sees bounded processing retry guidance after transient load failure', async ({ context, page, request }) => {
    await enableConsumerFixture(context);
    await enableConsumerProcessingStateFixture(context, 'transient-failure');
    const browserVisibleDataRequests = captureBrowserVisiblePartiesDataRequests(page);

    await page.goto('/me/privacy');

    await expect(page.getByRole('heading', { name: 'What we process about you' })).toBeVisible();
    await expect(page.getByRole('alert')).toContainText('Processing summary is unavailable.');
    await expect(page.getByRole('alert')).toContainText('Try again in a moment. Export and deletion tools remain available where possible.');
    await expect(page.getByRole('heading', { name: 'Export my data' })).toBeVisible();
    await expect(page.getByRole('heading', { name: 'Delete my data' })).toBeVisible();
    await expect(portalAction(page, 'Export my data')).toBeVisible();
    await expect(portalAction(page, 'Delete my data')).toBeVisible();
    await expect.poll(async () => (await latestProcessingRecordRequest(request))?.partyId ?? null).toBe('party-bound-001');
    await expect(page.getByText('Processing records fixture timeout.')).toHaveCount(0);
    await expect(page.getByText('party-bound-001')).toHaveCount(0);
    await expect(page.getByText('test-tenant')).toHaveCount(0);
    await expect(page.getByText('admin-e2e')).toHaveCount(0);
    await expect(page.getByText('corr-gdpr-e2e')).toHaveCount(0);
    expect(new URL(page.url()).pathname).toBe('/me/privacy');
    expect(browserVisibleDataRequests).toEqual([]);
  });

  test('bound Consumer requests and cancels erasure through the self-scoped path', async ({ context, page, request }) => {
    await enableConsumerFixture(context);
    const browserVisibleDataRequests = captureBrowserVisiblePartiesDataRequests(page);

    await page.goto('/me/privacy');
    await expect(page.getByRole('heading', { name: 'Delete my data' })).toBeVisible();
    await expect(page.getByText('You can cancel until deletion begins')).toBeVisible();
    await expect(page.getByText("Once it's done, it's permanent - we can't undo it.")).toBeVisible();
    await expectInteractiveShell(page);

    await portalAction(page, 'Delete my data').click();
    await expect(page.getByRole('dialog', { name: 'Confirm deletion request' })).toBeVisible();
    await expect(page.getByRole('dialog')).toContainText('You can cancel until deletion begins');
    await expect(page.getByRole('textbox')).toHaveCount(0);

    await page.getByRole('button', { name: 'Confirm delete my data' }).click();

    await expect.poll(async () => (await latestErasureRequest(request))?.partyId ?? null).toBe('party-bound-001');
    await expect(page.getByRole('status').filter({ hasText: 'Deletion requested.' })).toContainText('You can cancel until deletion begins');
    await expect(page.getByRole('button', { name: 'Cancel deletion request' })).toBeVisible();

    await page.getByRole('button', { name: 'Cancel deletion request' }).click();

    await expect.poll(async () => (await latestCancelErasureRequest(request))?.partyId ?? null).toBe('party-bound-001');
    await expect(page.getByRole('status').filter({ hasText: 'Deletion request cancelled.' })).toBeVisible();
    await expect(portalAction(page, 'Delete my data')).toBeEnabled();
    await expect(page.getByRole('button', { name: 'Cancel deletion request' })).toHaveCount(0);
    await expect(page.getByText('within 30 days')).toHaveCount(0);
    await expect(page.getByText('successfully deleted')).toHaveCount(0);
    expect(new URL(page.url()).pathname).toBe('/me/privacy');
    expect(browserVisibleDataRequests).toEqual([]);
  });

  test('bound Consumer cannot cancel erasure once deletion has begun', async ({ context, page, request }) => {
    await enableConsumerFixture(context);
    await enableConsumerErasureStatusFixture(context, 'key-destroyed');
    const browserVisibleDataRequests = captureBrowserVisiblePartiesDataRequests(page);

    await page.goto('/me/privacy');

    await expect(page.getByRole('heading', { name: 'Export my data' })).toBeVisible();
    await expect(page.getByRole('heading', { name: 'Delete my data' })).toBeVisible();
    await expect(page.getByRole('status').filter({ hasText: 'Deletion has begun.' })).toContainText(
      'Cancellation is no longer available.',
    );
    await expect(page.getByRole('button', { name: 'Cancel deletion request' })).toBeDisabled();
    await expect(page.getByText('Cancellation is unavailable after deletion begins.')).toBeVisible();
    await expect(portalAction(page, 'Delete my data')).toHaveCount(0);
    await expect(page.getByText('within 30 days')).toHaveCount(0);
    await expect(page.getByText('successfully deleted')).toHaveCount(0);
    await expect(page.getByText('party-bound-001')).toHaveCount(0);
    await expect.poll(async () => await gdprRequestCounts(request)).toEqual({
      addConsent: 0,
      revokeConsent: 0,
      exportData: 0,
      erasure: 0,
      cancelErasure: 0,
    });
    expect(new URL(page.url()).pathname).toBe('/me/privacy');
    expect(browserVisibleDataRequests).toEqual([]);
  });

  test('bound Consumer sees permanent erasure copy without a cancel action after deletion completes', async ({ context, page, request }) => {
    await enableConsumerFixture(context);
    await enableConsumerErasureStatusFixture(context, 'erased');
    const browserVisibleDataRequests = captureBrowserVisiblePartiesDataRequests(page);

    await page.goto('/me/privacy');

    await expect(page.getByRole('heading', { name: 'Export my data' })).toBeVisible();
    await expect(page.getByRole('heading', { name: 'Delete my data' })).toBeVisible();
    await expect(page.getByRole('status').filter({ hasText: "Once it's done, it's permanent - we can't undo it." })).toContainText("Once it's done, it's permanent - we can't undo it.");
    await expect(page.getByRole('button', { name: 'Cancel deletion request' })).toHaveCount(0);
    await expect(portalAction(page, 'Delete my data')).toHaveCount(0);
    await expect(page.getByText('reversible')).toHaveCount(0);
    await expect(page.getByText('successfully deleted')).toHaveCount(0);
    await expect(page.getByText('party-bound-001')).toHaveCount(0);
    await expect.poll(async () => await gdprRequestCounts(request)).toEqual({
      addConsent: 0,
      revokeConsent: 0,
      exportData: 0,
      erasure: 0,
      cancelErasure: 0,
    });
    expect(new URL(page.url()).pathname).toBe('/me/privacy');
    expect(browserVisibleDataRequests).toEqual([]);
  });

  test('bound Consumer sees retry guidance when the JSON download helper fails', async ({ context, page, request }) => {
    await enableConsumerFixture(context);
    const browserVisibleDataRequests = captureBrowserVisiblePartiesDataRequests(page);

    await page.goto('/me/privacy');
    await expectInteractiveShell(page);
    await page.evaluate(() => {
      HTMLAnchorElement.prototype.click = () => {
        throw new Error('download unavailable');
      };
    });

    await portalAction(page, 'Export my data').click();
    await expect(page.getByRole('status').filter({ hasText: 'Your JSON export is ready.' })).toContainText('Your JSON export is ready.');
    await expect.poll(async () => (await latestExportRequest(request))?.partyId ?? null).toBe('party-bound-001');

    await page.getByRole('button', { name: 'Download JSON' }).click();

    await expect(page.getByRole('alert')).toHaveCount(1);
    await expect(page.getByRole('alert')).toContainText('Your data is safe - try again.');
    await expect(page.getByText('Wait a short time, then retry the export.')).toBeVisible();
    await expect(page.getByRole('button', { name: 'Download JSON' })).toBeVisible();
    await expect(page.getByRole('region', { name: 'Export my data' }).getByText('completed')).toHaveCount(0);
    await expect.poll(async () => (await gdprRequestCounts(request)).exportData).toBe(1);
    expect(new URL(page.url()).pathname).toBe('/me/privacy');
    expect(browserVisibleDataRequests).toEqual([]);
  });
});

// Before the circuit renders, the upgraded Fluent input has no accessible name yet; target its labelled host's input.
const firstNameInput = (page: Page): Locator => page.locator('fluent-text-input[aria-label="First name"]').locator('input');

const observeProfileLiveRegion = async (page: Page) => {
  const status = page.locator('.hx-parties-profile [role="status"][aria-live="polite"]');
  await expect(status).toHaveCount(1);
  const tracker = await status.evaluateHandle((node) => {
    const profile = node.closest('.hx-parties-profile');
    const header = node.closest('.hx-parties-profile__header');
    let removed = false;
    let statusNodeMutations = 0;
    let attributeMutations = 0;
    const textHistory = [node.textContent?.trim() ?? ''];
    const containsStatus = (candidate: Node): boolean => candidate === node
      || (candidate instanceof Element
        && (candidate.contains(node)
          || candidate.matches('[role="status"]')
          || candidate.querySelector('[role="status"]') !== null));
    const recordMutations = (records: MutationRecord[]) => {
      for (const record of records) {
        const inProfile = profile?.contains(record.target)
          || header?.contains(record.target)
          || node.contains(record.target);
        if (record.type === 'attributes') {
          if (inProfile
            && (record.target === node
              || (record.attributeName === 'role' && record.oldValue === 'status')
              || (record.target instanceof Element
                && (record.target.matches('[role="status"]')
                  || record.target.contains(node))))) {
            attributeMutations++;
          }
          continue;
        }
        for (const removedNode of record.removedNodes) {
          if (removedNode.contains(profile)
            || (inProfile && (removedNode.contains(header) || containsStatus(removedNode)))) {
            removed = true;
            statusNodeMutations++;
          }
        }
        for (const addedNode of record.addedNodes) {
          if (addedNode.contains(profile)
            || (inProfile && (addedNode.contains(header) || containsStatus(addedNode)))) {
            statusNodeMutations++;
          }
        }
      }

      const text = node.textContent?.trim() ?? '';
      if (text !== textHistory.at(-1)) {
        textHistory.push(text);
      }
    };
    const observer = new MutationObserver(recordMutations);
    if (profile && header) {
      observer.observe(document.body, {
        childList: true,
        characterData: true,
        subtree: true,
        attributes: true,
        attributeOldValue: true,
        attributeFilter: ['role', 'aria-live'],
      });
    }
    const snapshot = () => {
      recordMutations(observer.takeRecords());
      return {
        profileFound: profile !== null,
        headerFound: header !== null,
        connected: node.isConnected,
        removed,
        statusNodeMutations,
        attributeMutations,
      };
    };
    return {
      node,
      snapshot,
      observedText: () => {
        recordMutations(observer.takeRecords());
        return textHistory;
      },
      disconnect: () => {
        observer.disconnect();
        return snapshot();
      },
    };
  });

  return {
    status,
    expectPreserved: async (): Promise<void> => {
      await expect(status).toHaveCount(1);
      const continuity = await status.evaluate((current, state) => ({
        sameNode: current === state.node,
        ...state.snapshot(),
      }), tracker);
      expect(continuity).toEqual({
        sameNode: true,
        profileFound: true,
        headerFound: true,
        connected: true,
        removed: false,
        statusNodeMutations: 0,
        attributeMutations: 0,
      });
    },
    expectTextSequence: async (...messages: string[]): Promise<void> => {
      const observed = await tracker.evaluate((state) => state.observedText());
      let position = -1;
      for (const message of messages) {
        const next = observed.indexOf(message, position + 1);
        expect(next, `Expected "${message}" in sequence, observed ${JSON.stringify(observed)}`).toBeGreaterThan(position);
        position = next;
      }
    },
    dispose: async (): Promise<void> => {
      await tracker.evaluate((state) => {
        state.disconnect();
      }).catch(() => undefined);
      await tracker.dispose();
    },
  };
};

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

const enableConsumerFixture = async (context: BrowserContext): Promise<void> => {
  await context.addCookies([
    {
      name: CONSUMER_COOKIE,
      value: 'bound',
      url: BASE_URL,
      sameSite: 'Lax',
    },
  ]);
};

const enableConsumerErasureStatusFixture = async (
  context: BrowserContext,
  status: 'pending' | 'key-destroyed' | 'verification-in-progress' | 'verified' | 'erased',
): Promise<void> => {
  await context.addCookies([
    {
      name: CONSUMER_ERASURE_STATUS_COOKIE,
      value: status,
      url: BASE_URL,
      sameSite: 'Lax',
    },
  ]);
};

const enableConsumerProcessingStateFixture = async (
  context: BrowserContext,
  status: 'empty' | 'transient-failure',
): Promise<void> => {
  await context.addCookies([
    {
      name: CONSUMER_PROCESSING_STATE_COOKIE,
      value: status,
      url: BASE_URL,
      sameSite: 'Lax',
    },
  ]);
};

const captureBrowserVisiblePartiesDataRequests = (page: Page): string[] => {
  const requests: string[] = [];
  page.on('request', (request) => {
    if (isBrowserVisiblePartiesDataRequest(request.url())) {
      requests.push(request.url());
    }
  });

  return requests;
};

const isBrowserVisiblePartiesDataRequest = (url: string): boolean => {
  const parsed = new URL(url);
  return parsed.pathname.includes('/api/v1/commands')
    || parsed.pathname.includes('/api/v1/queries');
};

const latestUpdateRequest = async (request: APIRequestContext): Promise<AdminPortalRequestCapture | undefined> => {
  const snapshot = await requestSnapshot(request);
  return snapshot.updateRequests.at(-1);
};

const latestAddConsentRequest = async (request: APIRequestContext): Promise<AdminPortalRequestCapture | undefined> => {
  const snapshot = await requestSnapshot(request);
  return snapshot.addConsentRequests.at(-1);
};

const latestRevokeConsentRequest = async (request: APIRequestContext): Promise<AdminPortalRequestCapture | undefined> => {
  const snapshot = await requestSnapshot(request);
  return snapshot.revokeConsentRequests.at(-1);
};

const latestExportRequest = async (request: APIRequestContext): Promise<AdminPortalRequestCapture | undefined> => {
  const snapshot = await requestSnapshot(request);
  return snapshot.exportRequests.at(-1);
};

const latestProcessingRecordRequest = async (request: APIRequestContext): Promise<AdminPortalRequestCapture | undefined> => {
  const snapshot = await requestSnapshot(request);
  return snapshot.processingRecordRequests.at(-1);
};

const latestErasureRequest = async (request: APIRequestContext): Promise<AdminPortalRequestCapture | undefined> => {
  const snapshot = await requestSnapshot(request);
  return snapshot.erasureRequests.at(-1);
};

const latestCancelErasureRequest = async (request: APIRequestContext): Promise<AdminPortalRequestCapture | undefined> => {
  const snapshot = await requestSnapshot(request);
  return snapshot.cancelErasureRequests.at(-1);
};

const domainCommandCount = async (request: APIRequestContext): Promise<number> => {
  const snapshot = await requestSnapshot(request);
  return snapshot.updateRequests.length
    + snapshot.addConsentRequests.length
    + snapshot.revokeConsentRequests.length
    + snapshot.exportRequests.length
    + snapshot.erasureRequests.length
    + snapshot.cancelErasureRequests.length;
};

const gdprRequestCounts = async (request: APIRequestContext): Promise<GdprRequestCounts> => {
  const snapshot = await requestSnapshot(request);
  return {
    addConsent: snapshot.addConsentRequests.length,
    revokeConsent: snapshot.revokeConsentRequests.length,
    exportData: snapshot.exportRequests.length,
    erasure: snapshot.erasureRequests.length,
    cancelErasure: snapshot.cancelErasureRequests.length,
  };
};

const requestSnapshot = async (request: APIRequestContext): Promise<AdminPortalE2eSnapshot> => {
  const response = await request.get(REQUESTS_ROUTE);
  expect(response.ok()).toBe(true);
  return await response.json() as AdminPortalE2eSnapshot;
};

const expectConsentSwitchDescription = async (control: Locator, expectedTextParts: string[]): Promise<void> => {
  await expect(control).toHaveAttribute('role', 'switch');
  await expect(control).toHaveAttribute('aria-checked', 'false');
  const describedBy = await control.getAttribute('aria-describedby');
  expect(describedBy, 'Consent switch must describe both purpose and lawful basis.').toBeTruthy();

  const descriptionText = await control.page().evaluate((ids) =>
    ids
      .split(/\s+/)
      .map((id) => document.getElementById(id)?.textContent?.trim() ?? '')
      .join(' '), describedBy ?? '');

  for (const expected of expectedTextParts) {
    expect(descriptionText).toContain(expected);
  }
};

interface NegotiationHeldAction {
  title: string;
  path: string;
  heading: string;
  erasureStatus?: 'pending';
  controls: (page: Page) => Locator[];
  act: (page: Page) => Promise<unknown>;
}

interface AdminPortalE2eSnapshot {
  updateRequests: AdminPortalRequestCapture[];
  addConsentRequests: AdminPortalRequestCapture[];
  revokeConsentRequests: AdminPortalRequestCapture[];
  exportRequests: AdminPortalRequestCapture[];
  processingRecordRequests: AdminPortalRequestCapture[];
  erasureRequests: AdminPortalRequestCapture[];
  cancelErasureRequests: AdminPortalRequestCapture[];
}

interface AdminPortalRequestCapture {
  kind: 'update' | 'add-consent' | 'revoke-consent' | 'export' | 'processing-records' | 'erasure' | 'cancel-erasure';
  query: string | null;
  page: number;
  pageSize: number;
  type: string | null;
  active: boolean | null;
  partyId: string | null;
}

interface GdprRequestCounts {
  addConsent: number;
  revokeConsent: number;
  exportData: number;
  erasure: number;
  cancelErasure: number;
}

declare global {
  interface Window {
    HexalithPartiesConsumerPortal?: {
      downloadJson: (fileName: string, contentType: string, streamReference?: unknown) => Promise<void>;
    };
    __consumerPrivacyExportDownload?: {
      fileName: string;
      contentType: string;
    };
  }
}
