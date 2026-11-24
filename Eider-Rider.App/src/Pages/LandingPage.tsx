import { Box, Button, Stack, Typography } from "@mui/material";
import { Link } from "react-router";

export const LandingPage = () => (
    <Box
        sx={{
            alignItems: "center",
            display: "flex",
            flexDirection: "column",
            justifyContent: "center",
            minHeight: "calc(100vh - 120px)",
            gap: 3,
        }}
    >
        <Typography component="h1" variant="h2">
            Eider Rider
        </Typography>
        <Stack direction="row" spacing={2}>
            <Button component={Link} to="/Login" variant="contained">
                Login
            </Button>
            <Button component={Link} to="/Register" variant="contained">
                Register
            </Button>
        </Stack>
    </Box>
);
