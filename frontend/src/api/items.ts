export type Item = { id: string; name: string; quantity: number }
export type ItemRequest = { name: string; quantity: number}

/** Thrown when the API says the user is not logged in (anymore). */
export class UnauthorizedError extends Error {
  constructor() {
    super('You are not logged in')
  }
}

async function request<T>(path = '', init?: RequestInit): Promise<T> {
    const response = await fetch(`/api/items${path}`, {
        ...init,
        headers: { 'Content-Type': 'application/json' },
        })
        if (response.status === 401) throw new UnauthorizedError()
        if (response.status === 403) throw new Error('You do not have permission to do this')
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
