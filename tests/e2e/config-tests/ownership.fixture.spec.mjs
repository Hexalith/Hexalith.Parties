import { expect, test } from '@playwright/test';

test('managed fixture is reachable', async ({ request }) => {
  const response = await request.get(`http://127.0.0.1:${process.env.PARTIES_OWNERSHIP_PORT}`);
  expect(await response.text()).toBe('managed fixture');
});
