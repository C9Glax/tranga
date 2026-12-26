export default defineNuxtPlugin({
    name: 'apiBaseUrl',
    async setup(nuxtApp) {
        // Typed explicitly: inferring them from nuxtApp is circular, its type includes what the plugins provide
        const configuredBaseUrl: string = nuxtApp.$config.public.api.baseUrl;
        const apiBaseUrl: string = configuredBaseUrl ? `http://${configuredBaseUrl}/api` : '/api';
        return { provide: { apiBaseUrl } };
    },
});
