import { useEffect, useState, type ReactNode } from 'react';
import { AuthContext } from './AuthContext.ts';

export const AuthProvider = ({ children }: { children: ReactNode }) => {
    const [token, setToken] = useState<string | null>(localStorage.getItem('token'));

    useEffect(() => {
        const handleTokenRefresh = () => setToken(localStorage.getItem('token'));
        const handleLogout = () => setToken(null);
        window.addEventListener('auth:token-refreshed', handleTokenRefresh);
        window.addEventListener('auth:logout', handleLogout);

        return () => {
            window.removeEventListener('auth:token-refreshed', handleTokenRefresh);
            window.removeEventListener('auth:logout', handleLogout);
        };
    }, []);

    const login = (newToken: string, refreshToken: string) => {
        localStorage.setItem('token', newToken);
        localStorage.setItem('refreshToken', refreshToken);
        setToken(newToken);
    };

    const logout = () => {
        localStorage.removeItem('token');
        localStorage.removeItem('refreshToken');
        setToken(null);
    };

    const isAuthenticated = !!token;

    return (
        <AuthContext.Provider value={{ token, isAuthenticated, login, logout }}>
            {children}
        </AuthContext.Provider>
    );
};