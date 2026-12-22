import { Stack } from 'expo-router'
import { StatusBar } from 'expo-status-bar'
import { AuthProvider } from '@/auth/AuthProvider'
import { CartProvider } from '@/cart/CartProvider'
import { FridgeProvider } from '@/fridge/FridgeProvider'

export default function RootLayout() {
  return (
    <AuthProvider>
      <FridgeProvider>
        <CartProvider>
          <StatusBar style="dark" />
          <Stack screenOptions={{ headerShown: false }} />
        </CartProvider>
      </FridgeProvider>
    </AuthProvider>
  )
}
