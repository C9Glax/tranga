import type { UseFetchOptions } from '#app';

// Nuxt's options only allow GET unless told otherwise, the searches are POSTs
type TrangaFetchOptions<T> = Omit<UseFetchOptions<T>, 'method'> & { method?: 'GET' | 'POST' };

export function useTranga<T>(url: string | (() => string), options: TrangaFetchOptions<T> = {}) {
    return useFetch(url, { ...options, server: false, $fetch: useNuxtApp().$tranga });
}
