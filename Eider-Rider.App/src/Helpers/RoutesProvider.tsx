import { createBrowserRouter, createRoutesFromElements, Route } from "react-router";
import { ProtectedRoute } from "../Auth/ProtectedRoute.tsx";
import { DriverPage } from "../Pages/DriverPage.tsx";
import { LandingPage } from "../Pages/LandingPage.tsx";
import { LoginPage } from "../Pages/LoginPage.tsx";
import { PassengerPage } from "../Pages/PassengerPage.tsx";
import { RegisterPage } from "../Pages/RegisterPage.tsx";
import { Layout } from "./Layout.tsx";

const routings = createBrowserRouter(
    createRoutesFromElements(
        <Route element={<Layout />}>
            <Route index element={<LandingPage />} />
            <Route path="/Login" element={<LoginPage />} />
            <Route path="/Register" element={<RegisterPage />} />
            <Route element={<ProtectedRoute allowedRoles={["Passenger"]} />}>
                <Route path="/Passenger" element={<PassengerPage />} />
            </Route>
            <Route element={<ProtectedRoute allowedRoles={["Driver"]} />}>
                <Route path="/Driver" element={<DriverPage />} />
            </Route>
        </Route>,
    ),
);

export default routings;
