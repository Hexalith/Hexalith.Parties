import { defineConfig, devices } from '@playwright/test';

export function partiesConfig(env: NodeJS.ProcessEnv) {
  const BASE_URL = env.BASE_URL ?? 'http://127.0.0.1:5072';
  const IS_CI = !!env.CI;

  return defineConfig({
    testDir: './specs',
    testIgnore: '**/shared-feedback-source.spec.ts',
    fullyParallel: true,
    forbidOnly: IS_CI,
    retries: IS_CI ? 2 : 0,
    workers: env.PLAYWRIGHT_WORKERS ? Number(env.PLAYWRIGHT_WORKERS) : 4,
    timeout: 60_000,
    expect: {
      timeout: 10_000,
    },
    reporter: [
      ['list'],
      ['html', { outputFolder: 'playwright-report', open: 'never' }],
      ['junit', { outputFile: 'test-results/junit.xml' }],
    ],
    use: {
      baseURL: BASE_URL,
      actionTimeout: 15_000,
      navigationTimeout: 30_000,
      trace: 'retain-on-failure',
      screenshot: 'only-on-failure',
      video: 'retain-on-failure',
      ignoreHTTPSErrors: true,
      testIdAttribute: 'data-testid',
    },
    projects: [
      {
        name: 'chromium',
        use: { ...devices['Desktop Chrome'] },
      },
    ],
    outputDir: 'test-results',
    webServer: env.PLAYWRIGHT_SKIP_WEBSERVER
      ? void 0
      : {
          command: IS_CI
            ? 'dotnet run --project ../../src/Hexalith.Parties.UI/Hexalith.Parties.UI.csproj --configuration Release --no-build --no-restore --no-launch-profile -- --urls http://127.0.0.1:5072'
            : 'dotnet run --project ../../src/Hexalith.Parties.UI/Hexalith.Parties.UI.csproj --configuration Debug --no-launch-profile -p:UseHexalithProjectReferences=true -p:UseNuGetDeps=false -p:NuGetAudit=true -p:NuGetAuditMode=all -p:NuGetAuditLevel=low -p:MinVerVersionOverride=1.0.0 -p:BuildInParallel=false -- --urls http://127.0.0.1:5072',
          url: BASE_URL,
          reuseExistingServer: false,
          timeout: 120_000,
          env: {
            ASPNETCORE_ENVIRONMENT: 'Test',
            Hexalith__Parties__AccessibilitySpecimens__Enabled: 'true',
            Hexalith__Parties__AdminPortalE2E__Enabled: 'true',
            Parties__BaseUrl: 'http://127.0.0.1:59999',
            Parties__Tenant: 'test-tenant',
            Parties__ConsumerPortal__PrivacyContactUrl: new URL('/__parties/specimens/consumer-portal/privacy-contact', BASE_URL).href,
            Parties__FrontComposer__UseSharedUiPrimitives: 'true',
          },
        },
  });
}

export default partiesConfig(process.env);
