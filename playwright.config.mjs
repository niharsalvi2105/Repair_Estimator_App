import { defineConfig } from '@playwright/test'

export default defineConfig({
  testDir: '.\\e2e',
  fullyParallel: false,
  workers: 2,
  timeout: 60000,
  expect: { timeout: 10000 },
  reporter: 'list',
  use: {
    baseURL: 'http://127.0.0.1:5186',
    browserName: 'chromium',
    // Headed runs open maximized; a null viewport lets the page fill the window.
    viewport: null,
    // SLOW_MO=1500 pauses after every browser action so a headed run is easy to watch.
    launchOptions: { args: ['--start-maximized'], slowMo: Number(process.env.SLOW_MO) || 0 },
    screenshot: 'only-on-failure',
    trace: 'retain-on-failure',
  },
  webServer: {
    command: 'npm run dev -- --host 127.0.0.1 --port 5186 --strictPort',
    env: { VITE_CONTRACT_LOOKUP_ENABLED: process.env.VITE_CONTRACT_LOOKUP_ENABLED ?? 'true' },
    url: 'http://127.0.0.1:5186',
    reuseExistingServer: false,
    timeout: 60000,
  },
})
