import {jwtDecode} from 'jwt-decode';
import {Navigate, Outlet, useLocation} from 'react-router';
import {useAuth} from './UseAuth.ts';

export type BackendRole = 'Admin' | 'Driver' | 'Passenger';

const roleClaimName = 'http://schemas.microsoft.com/ws/2008/06/identity/claims/role';

interface ProtectedRouteProps {
    allowedRoles?: BackendRole[];
}

export const ProtectedRoute = ({allowedRoles}: ProtectedRouteProps) => {
    const {isAuthenticated, token} = useAuth();
    const location = useLocation();

    if (!isAuthenticated) {
        return <Navigate to="/Login" state={{from: location}} replace/>;
    }

    if (allowedRoles && token) {
        try {
            const payload = jwtDecode<Record<string, unknown>>(token);
            const claim = payload[roleClaimName] ?? payload.role;
            const userRoles = typeof claim === 'string'
                ? [claim]
                : Array.isArray(claim)
                    ? claim.filter((role): role is string => typeof role === 'string')
                    : [];

            if (!allowedRoles.some((role) => userRoles.includes(role))) {
                return <Navigate to="/" replace/>;
            }
        } catch {
            return <Navigate to="/Login" state={{from: location}} replace/>;
        }
    }

    return <Outlet/>;
};