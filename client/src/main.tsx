import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { BrowserRouter } from 'react-router-dom'
import '@fontsource/ibm-plex-sans-arabic/400.css'
import '@fontsource/ibm-plex-sans-arabic/600.css'
import '@fontsource/lalezar/400.css'
import './styles/base.css'
import './styles/food.css'
import './styles/party-admin.css'
import { App } from './App'
import { AuthProvider } from './auth/AuthProvider'
import { CartProvider } from './cart/CartProvider'
import { FridgeProvider } from './FridgeProvider'

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <BrowserRouter>
      <AuthProvider>
        <FridgeProvider>
          <CartProvider>
            <App />
          </CartProvider>
        </FridgeProvider>
      </AuthProvider>
    </BrowserRouter>
  </StrictMode>,
)
