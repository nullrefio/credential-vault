/// <reference types="vitest/config" />
import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

export default defineConfig({
  plugins: [react()],
  server: {
    port: 5694,
    proxy: {
      // The site talks to the API through a relative /api/v1 base URL, so the same client code works behind
      // nginx in production with no CORS negotiation.
      '/api': {
        target: process.env.VITE_API_TARGET ?? 'http://localhost:6250',
        changeOrigin: true,
      },
    },
  },
  test: {
    // Unit and component tests live beside the code as *.test.ts(x). The Playwright suite in e2e/ uses *.spec.ts.
    include: ['src/**/*.test.{ts,tsx}'],
    environment: 'jsdom',
  },
})
