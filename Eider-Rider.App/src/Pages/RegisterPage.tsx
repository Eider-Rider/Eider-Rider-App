import { Alert, Box, Button, FormControl, InputLabel, MenuItem, Paper, Select, Stack, TextField, Typography } from "@mui/material";
import { useState, type FormEvent } from "react";
import { Link, useNavigate } from "react-router";
import { ApiClient } from "../Helpers/ApiClient.ts";
import { EIDER_USER_REGISTER_DRIVER_URL, EIDER_USER_REGISTER_PASSENGER_URL } from "../Consts.ts";

export const RegisterPage = () => {
    const navigate = useNavigate();
    const [username, setUsername] = useState("");
    const [email, setEmail] = useState("");
    const [phoneNumber, setPhoneNumber] = useState("");
    const [password, setPassword] = useState("");
    const [role, setRole] = useState<"passenger" | "driver">("passenger");
    const [error, setError] = useState("");
    const [loading, setLoading] = useState(false);

    const handleSubmit = async (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        setError("");
        setLoading(true);

        try {
            const endpoint = role === "driver" ? EIDER_USER_REGISTER_DRIVER_URL : EIDER_USER_REGISTER_PASSENGER_URL;
            const response = await ApiClient.post(endpoint, { username, email, phoneNumber, password });
            if (response.status >= 400) {
                throw new Error("Signing up failed");
            }
            navigate("/Login", { replace: true });
        } catch {
            setError("Could not create your account. Check your details and try again.");
        } finally {
            setLoading(false);
        }
    };

    return (
        <Box sx={{ display: "flex", justifyContent: "center", p: 2 }}>
            <Paper component="form" onSubmit={handleSubmit} sx={{ maxWidth: 420, p: 4, width: "100%" }}>
                <Stack spacing={2}>
                    <Typography component="h1" variant="h4">Register</Typography>
                    {error && <Alert severity="error">{error}</Alert>}
                    <TextField label="Username" value={username} onChange={(event) => setUsername(event.target.value)} required />
                    <TextField label="Email" type="email" value={email} onChange={(event) => setEmail(event.target.value)} required />
                    <TextField
                        label="Phone number"
                        type="tel"
                        autoComplete="tel"
                        value={phoneNumber}
                        onChange={(event) => setPhoneNumber(event.target.value)}
                        required
                    />
                    <TextField label="Password" type="password" value={password} onChange={(event) => setPassword(event.target.value)} required />
                    <FormControl>
                        <InputLabel id="account-type-label">Account type</InputLabel>
                        <Select
                            labelId="account-type-label"
                            label="Account type"
                            value={role}
                            onChange={(event) => setRole(event.target.value as "passenger" | "driver")}
                        >
                            <MenuItem value="passenger">Passenger</MenuItem>
                            <MenuItem value="driver">Driver</MenuItem>
                        </Select>
                    </FormControl>
                    <Button type="submit" variant="contained" disabled={loading}>
                        {loading ? "Signing up…" : "Sign up"}
                    </Button>
                    <Button component={Link} to="/Login">Already have an account? Login</Button>
                </Stack>
            </Paper>
        </Box>
    );
};
