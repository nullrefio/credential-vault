import js from '@eslint/js'
import eslintConfigPrettier from 'eslint-config-prettier/flat'
import reactHooks from 'eslint-plugin-react-hooks'
import { reactRefresh } from 'eslint-plugin-react-refresh'
import { defineConfig, globalIgnores } from 'eslint/config'
import globals from 'globals'
import tseslint from 'typescript-eslint'

// ESLint 9 flat config: the standard Vite + React + TypeScript setup, with eslint-config-prettier last so
// formatting is left entirely to Prettier.
export default defineConfig([
  globalIgnores([
    'dist',
    'node_modules',
    'playwright-report',
    'test-results',
    'playwright/.cache',
    // Generated from openapi.json by `npm run generate:api`; never edited by hand.
    'src/lib/api-schema.d.ts',
  ]),
  {
    files: ['src/**/*.{ts,tsx}'],
    extends: [
      js.configs.recommended,
      tseslint.configs.recommended,
      reactHooks.configs.flat.recommended,
      reactRefresh.configs.vite(),
    ],
    languageOptions: {
      ecmaVersion: 2022,
      globals: globals.browser,
    },
    rules: {
      // Hooks sit beside their provider, and small pure helpers beside the component they serve, on purpose.
      'react-refresh/only-export-components': [
        'warn',
        {
          allowConstantExport: true,
          allowExportNames: [
            'useAuth',
            'useMe',
            'useToast',
            'useTheme',
            'useSubmitOnce',
            'fieldError',
            'dateSpan',
            'daysBack',
            'messageHeadline',
            'sendSummary',
            'VMS_LABEL',
          ],
        },
      ],
    },
  },
  {
    // Node-side code: the Playwright suite and its config, scripts, tool configs.
    files: ['e2e/**/*.{ts,mjs,js}', 'scripts/**/*.mjs', '*.{ts,js,mjs}'],
    extends: [js.configs.recommended, tseslint.configs.recommended],
    languageOptions: {
      ecmaVersion: 2022,
      globals: globals.node,
    },
  },
  eslintConfigPrettier,
])
