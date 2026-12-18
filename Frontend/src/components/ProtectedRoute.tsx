import { useEffect, useState } from "react";
import { Outlet, Navigate } from "react-router-dom";
import { useAuthStore } from "../store/useAuth";
import { useUserStore } from "../store/useUser";
import { userApi } from "../api/axios";
import type { UserRole } from "../types/user";

interface ProtectedRouteProps {
    allowedRoles?: UserRole[];
    redirectTo?: string;
}

export const ProtectedRoute = ({allowedRoles, redirectTo = "/main",}: ProtectedRouteProps) => {
    const isAuthenticated = useAuthStore((state) => state.isAuthenticated);
    const loading = useAuthStore((state) => state.loading);
    const setIsAuthenticated = useAuthStore((state) => state.setIsAuthenticated);
    const setLoading = useAuthStore((state) => state.setLoading);

    const user = useUserStore((state) => state.user);
    const setUser = useUserStore((state) => state.setUser);
    const hasRole = useUserStore((state) => state.hasRole);

    const [isChecking, setIsChecking] = useState(() => !user);

    useEffect(() => {
        if (isAuthenticated && user) {
            setLoading(false);
            setIsChecking(false);
            return;
        }

        let isMounted = true;

        const checkAuthStatus = async () => {
            setIsChecking(true);
            try {
                const userResponse = await userApi.get("/current");
                if (!isMounted)
                    return;
                setUser(userResponse.data);
                setIsAuthenticated(true);
            } catch {
                if (!isMounted)
                    return;
                setIsAuthenticated(false);
                setUser(null);
            } finally {
                if (isMounted) {
                    setLoading(false);
                    setIsChecking(false);
                }
            }
        };

        checkAuthStatus();

        return () => {
            isMounted = false;
        };
    }, [isAuthenticated, user, setIsAuthenticated, setLoading, setUser]);

    if (loading || isChecking) {
        return (
            <div className="min-h-screen flex items-center justify-center bg-slate-50">
                <div className="text-slate-500 font-medium animate-pulse">
                    Authenticating...
                </div>
            </div>
        );
    }

    if (!isAuthenticated || !user) {
        return <Navigate to="/login" replace />;
    }

    if (allowedRoles && allowedRoles.length > 0 && !hasRole(allowedRoles)) {
        return <Navigate to={redirectTo} replace />;
    }

    return <Outlet />;
};