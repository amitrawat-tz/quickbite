import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// The app calls the API on its own origin (/api/...), and the dev server forwards those calls.
// No CORS setup is needed in the API. Point it at another API with QUICKBITE_API_URL,
// e.g. QUICKBITE_API_URL=http://localhost:5080 npm run dev   (the API started with `dotnet run`).
const apiUrl = process.env.QUICKBITE_API_URL ?? 'http://localhost:8080'

export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    proxy: {
      '/api': apiUrl,
      '/health': apiUrl,
    },
  },
  preview: {
    proxy: {
      '/api': apiUrl,
    },
  },
})
