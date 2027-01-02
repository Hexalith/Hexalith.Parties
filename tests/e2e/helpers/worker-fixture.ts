import { expect, test as base } from '@playwright/test';

export const E2E_WORKER_HEADER = 'X-Parties-E2e-Worker';
export const E2E_WORKER_COOKIE = 'parties-e2e-worker';

export const test = base.extend({
  extraHTTPHeaders: async ({ extraHTTPHeaders }, use, testInfo) => {
    await use({
      ...extraHTTPHeaders,
      [E2E_WORKER_HEADER]: `worker-${testInfo.parallelIndex}`,
    });
  },
  context: async ({ context, baseURL }, use, testInfo) => {
    const url = baseURL ?? process.env.BASE_URL ?? 'http://127.0.0.1:5072';
    await context.addCookies([
      {
        name: E2E_WORKER_COOKIE,
        value: `worker-${testInfo.parallelIndex}`,
        url,
      },
    ]);
    await use(context);
  },
});

export { expect };
export type { APIRequestContext, BrowserContext, Locator, Page } from '@playwright/test';
