export type Item = { id: string; name: string; quantity: number }
export type ItemRequest = { name: string; quantity: number}

async function request<T>(path = '', init?: RequestInit): Promise<T> {
    const response = await fetch(`/api/items${path}`, {
        ...init,
        headers: { 'Content-Type': 'application/json' },
        })
        if (!response.ok) throw new Error(`API call failed: (${response.status})`)
            return response.status === 204 ? (undefined as T) : response.json()
}

export const getItems = () => request<Item[]>()
export const createItem = (item: ItemRequest) =>
  request<Item>('', { method: 'POST', body: JSON.stringify(item) })
export const updateItem = (id: string, item: ItemRequest) =>
  request<Item>(`/${id}`, { method: 'PUT', body: JSON.stringify(item) })
export const deleteItem = (id: string) =>
  request<void>(`/${id}`, { method: 'DELETE' })