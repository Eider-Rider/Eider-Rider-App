import axios, { type AxiosError, type InternalAxiosRequestConfig } from 'axios';
import { API_URL, EIDER_USER_REFRESH_TOKEN_URL } from '../Consts';

interface TokenResponse {
    accessToken: string;
    refreshToken: string;
}

interface RetriableRequestConfig extends InternalAxiosRequestConfig {
    _retry?: boolean;
}

let refreshRequest: Promise<string> | null = null;

export const ApiClient = axios.create({
    baseURL: API_URL,
});

ApiClient.interceptors.response.use((response) => response, async (error: AxiosError) => {
    const request = error.config as RetriableRequestConfig | undefined;
    const isUnauthorized = error.response?.status === 401;
    const isLoginRequest = request?.url?.includes('/users/login');

    if (isUnauthorized && request && !request._retry && !isLoginRequest) {
        const refreshToken = localStorage.getItem('refreshToken');
        if (refreshToken) {
            request._retry = true;
            refreshRequest ??= axios.post<TokenResponse>(`${API_URL}${EIDER_USER_REFRESH_TOKEN_URL}`, { refreshToken })
                .then(({ data }) => {
                    if (!data.accessToken || !data.refreshToken) {
                        throw new Error('Refresh response did not contain both authentication tokens');
                    }
                    localStorage.setItem('token', data.accessToken);
                    localStorage.setItem('refreshToken', data.refreshToken);
                    window.dispatchEvent(new Event('auth:token-refreshed'));
                    return data.accessToken;
                })
                .catch((refreshError: unknown) => {
                    localStorage.removeItem('token');
                    localStorage.removeItem('refreshToken');
                    window.dispatchEvent(new Event('auth:logout'));
                    throw refreshError;
                })
                .finally(() => {
                    refreshRequest = null;
                });

            try {
                const accessToken = await refreshRequest;
                request.headers.Authorization = `Bearer ${accessToken}`;
                return ApiClient(request);
            } catch {
                return error.response;
            }
        }

        localStorage.removeItem('token');
        localStorage.removeItem('refreshToken');
        window.dispatchEvent(new Event('auth:logout'));
    }

    if (error.response && error.response.status < 500) {
        return error.response;
    }

    return Promise.reject(new Error("Could not connect to the server. Please try again later."));
});

ApiClient.interceptors.request.use((config) => {
    const token = localStorage.getItem('token');
    if (token) {
        config.headers.Authorization = `Bearer ${token}`;
    }
    return config;
});