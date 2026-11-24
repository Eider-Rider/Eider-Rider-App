import { Alert, Button, Paper, Stack, TextField, Typography, Box } from "@mui/material";
import { useState, type FormEvent } from "react";
import { ApiClient } from "../Helpers/ApiClient.ts";
import { EIDER_USER_LOGIN_URL } from "../Consts.ts";
import {useAuth} from "../Auth/UseAuth.ts";
import { useNavigate, useLocation } from "react-router";
import LockOutlinedIcon from "@mui/icons-material/LockOutlined";
import { jwtDecode } from "jwt-decode";

const roleClaimName = "http://schemas.microsoft.com/ws/2008/06/identity/claims/role";

const getDefaultRoute = (accessToken: string) => {
    const claims = jwtDecode<Record<string, unknown>>(accessToken);
    const roleClaim = claims[roleClaimName] ?? claims.role;
    const roles = typeof roleClaim === "string"
        ? [roleClaim]
        : Array.isArray(roleClaim)
            ? roleClaim.filter((role): role is string => typeof role === "string")
            : [];

    if (roles.includes("Passenger")) {
        return "/Passenger";
    }
    if (roles.includes("Driver")) {
        return "/Driver";
    }
    return "/";
};

export const LoginPage = () => {
    const { login } = useAuth();
    const navigate = useNavigate();
    const location = useLocation();

    const [loading, setLoading] = useState(false);
    const [email, setEmail] = useState("");
    const [password, setPassword] = useState("");
    const [error, setError] = useState("");

    const handleSubmit = async (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        setLoading(true);
        setError("");

        try {
            const response = await ApiClient.post<{ accessToken: string; refreshToken: string }>(EIDER_USER_LOGIN_URL, { email, password });
            if (response.status >= 400) {
                setError(response.status === 401
                    ? "Email or password is incorrect."
                    : `Login failed (HTTP ${response.status}).`);
                return;
            }
            if (!response.data.accessToken || !response.data.refreshToken) {
                throw new Error("Login response did not contain both authentication tokens");
            }

            login(response.data.accessToken, response.data.refreshToken);
            const origin = location.state?.from?.pathname || getDefaultRoute(response.data.accessToken);
            navigate(origin, { replace: true });
        } catch (error) {
            setError(error instanceof Error
                ? error.message
                : "Could not reach the API. Check that the backend is running and accessible.");
        } finally {
            setLoading(false);
        }
    };

    return (
        <Box sx={{ 
            display: 'flex', 
            justifyContent: 'center', 
            alignItems: 'center', 
            minHeight: 'calc(100vh - 80px)',
            p: 2
        }}>
            <Paper component="form" onSubmit={handleSubmit} elevation={6} sx={{ 
                p: { xs: 2, sm: 4 }, 
                width: '100%', 
                maxWidth: 450 
            }}>
                <Stack spacing={3} alignItems="center">
                    <Box sx={{ 
                        backgroundColor: '#9cbbb3', 
                        borderRadius: '50%', 
                        p: 1.5,
                        display: 'flex',
                        alignItems: 'center',
                        justifyContent: 'center'
                    }}>
                        <LockOutlinedIcon sx={{ fontSize: 32, color: '#323232' }} />
                    </Box>
                    <Typography variant="h5" sx={{ fontWeight: 'bold', textAlign: 'center' }}>
                        Log in
                    </Typography>
                    <TextField
                        required
                        fullWidth
                        id="email-field"
                        label="Email"
                        variant="outlined"
                        value={email}
                        onChange={(e) => setEmail(e.target.value)}
                        error={!!error}
                        size="medium"
                    />
                    <TextField
                        required
                        fullWidth
                        type="password"
                        id="password-field"
                        label="Password"
                        variant="outlined"
                        value={password}
                        onChange={(e) => setPassword(e.target.value)}
                        error={!!error}
                        size="medium"
                    />
                    {error && <Alert severity="error">{error}</Alert>}
                    <Button
                        type="submit"
                        fullWidth
                        disabled={loading}
                        variant="contained"
                        size="large"
                        sx={{ 
                            height: 48, 
                            color: '#323232', 
                            backgroundColor: '#9cbbb3',
                            '&:hover': {
                                backgroundColor: '#8aa9a1',
                            }
                        }}
                    >
                        {loading ? "Logging in…" : "Log in"}
                    </Button>
                </Stack>
            </Paper>
        </Box>
    )
}