import {CssBaseline} from "@mui/material";
import routings from "./Helpers/RoutesProvider.tsx";
import {RouterProvider} from "react-router";
import React from "react";
import ReactDOM from 'react-dom/client'
import {AuthProvider} from "./Auth/AuthProvider.tsx";
import {createTheme, ThemeProvider} from "@mui/material/styles";

const theme = createTheme({
    palette: {
        primary: {
            main: "#9cbbb3",
            contrastText: "#323232",
        },
    },
});

ReactDOM.createRoot(document.getElementById('root')!).render(
    <React.StrictMode>
        <ThemeProvider theme={theme}>
            <AuthProvider>
                <CssBaseline />
                <RouterProvider router={routings} />
            </AuthProvider>
        </ThemeProvider>
    </React.StrictMode>
)