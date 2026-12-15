import { createContext, useContext } from 'react'

export type CartInfo = {
  /** Ids of the dishes in the cart; empty for visitors. */
  ids: string[]
  /** Asks the server again. Call it after anything that changes the cart. */
  refresh: () => void
}

/** Lets the header show the number while any page adds to the cart. */
export const CartContext = createContext<CartInfo>({ ids: [], refresh: () => {} })

export const useCart = () => useContext(CartContext)
