import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { Provider } from 'react-redux'
import { PrimeReactProvider } from 'primereact/api'
import { store } from './store'
import { AppRouter } from './routes'
import { initAuth } from './features/auth'
import { ThemeProvider } from './contexts/ThemeContext'

// PrimeReact styles (theme is loaded dynamically by ThemeProvider)
import 'primereact/resources/primereact.min.css'
import 'primeicons/primeicons.css'
import 'primeflex/primeflex.css'

import './index.css'
import './theme-overrides.css'

// Initialize auth state from localStorage
store.dispatch(initAuth())

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <ThemeProvider>
      <PrimeReactProvider>
        <Provider store={store}>
          <AppRouter />
        </Provider>
      </PrimeReactProvider>
    </ThemeProvider>
  </StrictMode>,
)
