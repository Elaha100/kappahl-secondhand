export async function api<T>(
  token: string,
  path: string,
  options: RequestInit = {},
): Promise<T> {
  const headers = new Headers(options.headers)
  headers.set('Authorization', `Bearer ${token}`)
  headers.set('Content-Type', 'application/json')

  const response = await fetch(`/api/${path}`, { ...options, headers })

  if (!response.ok) {
    const data = await response.json().catch(() => null)
    throw new Error(
      data?.message ?? `Åtgärden nekades (${response.status}).`,
    )
  }

  return response.json() as Promise<T>
}
