import { readFileSync, writeFileSync } from 'node:fs'
import react from '@vitejs/plugin-react'
import { defineConfig, loadEnv, type Plugin } from 'vite'

/** Writes the API's address into the built `_headers`: the page may call nothing else (D-107). */
function apiInHeaders(apiUrl: string): Plugin {
  // The live party uses the same address as a WebSocket: https → wss.
  const { origin } = new URL(apiUrl)
  const allowed = `${origin} ${origin.replace(/^http/, 'ws')}`
  return {
    name: 'api-in-headers',
    apply: 'build',
    closeBundle() {
      const file = new URL('dist/_headers', import.meta.url)
      const headers = readFileSync(file, 'utf8')
      if (!headers.includes('connect-src {api};')) throw new Error('_headers has no "connect-src {api};" to fill.')
      writeFileSync(file, headers.replace('connect-src {api};', `connect-src ${allowed};`))
    },
  }
}

// https://vite.dev/config/
export default defineConfig(({ mode }) => {
  const apiUrl = loadEnv(mode, import.meta.dirname).VITE_API_URL ?? 'http://localhost:5095' // as in api/client.ts
  return { plugins: [react(), apiInHeaders(apiUrl)] }
})
