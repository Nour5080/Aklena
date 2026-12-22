import { useRouter } from 'expo-router'
import { DishList } from '@/components/DishList'

export default function Dishes() {
  const router = useRouter()
  return <DishList onOpen={(id) => router.push({ pathname: '/dishes/[id]', params: { id } })} />
}
