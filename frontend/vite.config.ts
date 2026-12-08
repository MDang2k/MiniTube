import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
  server: {
    // `npm run dev`: API calls go through the gateway, so the browser sees a single origin (no CORS).
    proxy: { '/api': 'http://localhost:8080' },
  },
})
