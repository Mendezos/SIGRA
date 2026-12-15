import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

// Las librerías grandes van en archivos aparte: el navegador las guarda en caché y la carga inicial
// no supera el límite recomendado de 500 kB por archivo.
function separarLibrerias(id) {
  if (!id.includes('node_modules')) return undefined
  if (/[\\/]node_modules[\\/](recharts|d3-[^\\/]+|victory-vendor|internmap|decimal\.js-light|es-toolkit|immer|reselect|@reduxjs|react-redux|redux)[\\/]/.test(id)) return 'graficos'
  if (/[\\/]node_modules[\\/](react|react-dom|scheduler)[\\/]/.test(id)) return 'react'
  if (/[\\/]node_modules[\\/]lucide-react[\\/]/.test(id)) return 'iconos'
  return 'librerias'
}

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
  build: {
    rollupOptions: {
      output: { manualChunks: separarLibrerias },
    },
  },
})
