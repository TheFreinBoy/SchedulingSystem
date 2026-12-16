import { tokenStorage } from './tokenStorage';

const BASE_URL = import.meta.env.VITE_API_URL || 'http://localhost:5110/api';

export class ApiError extends Error {
    constructor(message, status, details = null) {
        super(message);
        this.name = 'ApiError';
        this.status = status;
        this.details = details;
    }
}

function buildQueryString(params) {
    if (!params) return '';
    const searchParams = new URLSearchParams();
    Object.entries(params).forEach(([key, value]) => {
        if (value !== undefined && value !== null && value !== '') {
            searchParams.append(key, String(value));
        }
    });
    const query = searchParams.toString();
    return query ? `?${query}` : '';
}

async function parseErrorMessage(response) {
    const contentType = response.headers.get('content-type') || '';
    if (contentType.includes('json')) {
        const data = await response.json().catch(() => null);
        if (data) {
            if (typeof data.detail === 'string' && data.detail.trim()) return { message: data.detail, data };
            if (typeof data.message === 'string' && data.message.trim()) return { message: data.message, data };
            if (data.errors && typeof data.errors === 'object') {
                const firstError = Object.values(data.errors).flat()[0];
                if (firstError) return { message: String(firstError), data };
            }
            if (typeof data.title === 'string' && data.title.trim()) return { message: data.title, data };
        }
    }

    const text = await response.text().catch(() => '');
    return {
        message: text.trim() || `Помилка запиту (${response.status})`,
        data: null,
    };
}

async function request(endpoint, { method = 'GET', body, params, headers = {}, signal } = {}) {
    const token = tokenStorage.get();
    const hasBody = body !== undefined;

    const mergedHeaders = {
        ...(hasBody ? { 'Content-Type': 'application/json' } : {}),
        ...(token ? { Authorization: `Bearer ${token}` } : {}),
        ...headers,
    };

    const response = await fetch(`${BASE_URL}${endpoint}${buildQueryString(params)}`, {
        method,
        headers: mergedHeaders,
        body: hasBody ? JSON.stringify(body) : undefined,
        signal,
    });

    if (response.status === 401) {
        tokenStorage.clear();
        window.dispatchEvent(new Event('auth:unauthorized'));
    }

    if (!response.ok) {
        const { message, data } = await parseErrorMessage(response);
        throw new ApiError(message, response.status, data);
    }

    if (response.status === 204) {
        return null;
    }

    const contentType = response.headers.get('content-type') || '';
    if (contentType.includes('json')) {
        return response.json();
    }

    const text = await response.text();
    return text ? JSON.parse(text) : null;
}

export const httpClient = {
    get: (endpoint, options) => request(endpoint, { ...options, method: 'GET' }),
    post: (endpoint, body, options) => request(endpoint, { ...options, method: 'POST', body }),
    put: (endpoint, body, options) => request(endpoint, { ...options, method: 'PUT', body }),
    delete: (endpoint, options) => request(endpoint, { ...options, method: 'DELETE' }),
};
