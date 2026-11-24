import {Alert, Button, CircularProgress, Dialog, DialogActions, DialogContent, DialogTitle, List, ListItem, Stack, Typography} from "@mui/material";
import {useEffect, useState} from "react";
import {CircleMarker, MapContainer, Polyline, TileLayer, Tooltip as MapTooltip} from "react-leaflet";
import {EIDER_ROUTE_CANCEL_URL, EIDER_ROUTE_CURRENT_URL, EIDER_ROUTE_PATH_URL} from "../Consts.ts";
import {ApiClient} from "./ApiClient.ts";
import {RouteFuelCost} from "./RouteFuelCost.tsx";
import "leaflet/dist/leaflet.css";

interface DriverRoute {
    id: string;
    startAddressName: string;
    startLongitude: number;
    startLatitude: number;
    endAddressName: string;
    endLongitude: number;
    endLatitude: number;
    distance: number;
    departureTime: string;
    arrivalTime: string;
}

const formatDateTime = (value: string) => new Date(value).toLocaleString();

const RecommendedRoute = ({route}: {route: DriverRoute}) => {
    const [path, setPath] = useState<[number, number][]>([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");

    useEffect(() => {
        const controller = new AbortController();
        const loadPath = async () => {
            try {
                const response = await ApiClient.get<unknown>(EIDER_ROUTE_PATH_URL, {
                    headers: {routeId: route.id},
                    signal: controller.signal,
                });
                if (controller.signal.aborted) return;
                if (response.status >= 400) {
                    setError(response.status === 404
                        ? "The recommended route is unavailable."
                        : `Could not load the recommended route (HTTP ${response.status}).`);
                    return;
                }
                const coordinates = response.data;
                if (!Array.isArray(coordinates) || coordinates.length < 2 ||
                    !coordinates.every((point: unknown) => Array.isArray(point) && point.length === 2 &&
                        typeof point[0] === "number" && Number.isFinite(point[0]) && Math.abs(point[0]) <= 180 &&
                        typeof point[1] === "number" && Number.isFinite(point[1]) && Math.abs(point[1]) <= 90)) {
                    setError("The recommended route contains invalid or missing coordinates.");
                    return;
                }
                setPath(coordinates.map(([longitude, latitude]: [number, number]) => [latitude, longitude]));
            } catch (requestError) {
                if (!controller.signal.aborted) {
                    setError(requestError instanceof Error ? requestError.message : "Could not load the recommended route.");
                }
            } finally {
                if (!controller.signal.aborted) setLoading(false);
            }
        };
        void loadPath();
        return () => controller.abort();
    }, [route.id]);

    if (loading) return <Stack alignItems="center" sx={{py: 4}}><CircularProgress /></Stack>;
    if (error) return <Alert severity="error">{error}</Alert>;

    const start: [number, number] = [route.startLatitude, route.startLongitude];
    const end: [number, number] = [route.endLatitude, route.endLongitude];
    return (
        <MapContainer bounds={[...path, start, end]} boundsOptions={{padding: [30, 30], maxZoom: 15}}
                      style={{height: 400, width: "100%"}}>
            <TileLayer
                attribution='&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors'
                url="https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png"
            />
            <Polyline positions={path} pathOptions={{color: "#315f56", weight: 5}} />
            <CircleMarker center={start} pathOptions={{color: "#1769aa", fillOpacity: 1, radius: 8}}>
                <MapTooltip>Start: {route.startAddressName}</MapTooltip>
            </CircleMarker>
            <CircleMarker center={end} pathOptions={{color: "#b3261e", fillOpacity: 1, radius: 8}}>
                <MapTooltip>Destination: {route.endAddressName}</MapTooltip>
            </CircleMarker>
        </MapContainer>
    );
};

export const DriverRoutesDialog = ({onClose}: {onClose: () => void}) => {
    const [routes, setRoutes] = useState<DriverRoute[]>([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");
    const [selectedRoute, setSelectedRoute] = useState<DriverRoute | null>(null);
    const [routeToCancel, setRouteToCancel] = useState<DriverRoute | null>(null);
    const [cancelling, setCancelling] = useState(false);
    const [cancelError, setCancelError] = useState("");

    useEffect(() => {
        const controller = new AbortController();
        const loadRoutes = async () => {
            try {
                const response = await ApiClient.get<DriverRoute[]>(EIDER_ROUTE_CURRENT_URL, {signal: controller.signal});
                if (controller.signal.aborted) return;
                if (response.status >= 400) {
                    setError(`Could not load your routes (HTTP ${response.status}).`);
                } else {
                    setRoutes(response.data);
                }
            } catch (requestError) {
                if (!controller.signal.aborted) {
                    setError(requestError instanceof Error ? requestError.message : "Could not load your routes.");
                }
            } finally {
                if (!controller.signal.aborted) setLoading(false);
            }
        };
        void loadRoutes();
        return () => controller.abort();
    }, []);

    const cancelRoute = async () => {
        if (!routeToCancel || cancelling) return;

        setCancelling(true);
        setCancelError("");
        try {
            const url = EIDER_ROUTE_CANCEL_URL.replace("{routeId}", encodeURIComponent(routeToCancel.id));
            const response = await ApiClient.delete(url);
            if (response.status !== 204) {
                setCancelError(response.status === 404
                    ? "This route is no longer available."
                    : `Could not cancel the route (HTTP ${response.status}).`);
                return;
            }
            setRoutes((current) => current.filter((route) => route.id !== routeToCancel.id));
            setRouteToCancel(null);
        } catch (requestError) {
            setCancelError(requestError instanceof Error ? requestError.message : "Could not cancel the route.");
        } finally {
            setCancelling(false);
        }
    };

    return (
        <>
        <Dialog open onClose={() => { if (!routeToCancel) onClose(); }} fullWidth maxWidth="sm" aria-labelledby="driver-routes-title">
            <DialogTitle id="driver-routes-title">{selectedRoute ? "Recommended route" : "Your routes"}</DialogTitle>
            <DialogContent>
                {selectedRoute ? (
                    <Stack spacing={2} sx={{pt: 1}}>
                        <Typography>{selectedRoute.startAddressName} to {selectedRoute.endAddressName}</Typography>
                        <RecommendedRoute key={selectedRoute.id} route={selectedRoute} />
                        <RouteFuelCost key={selectedRoute.id} distance={selectedRoute.distance} />
                    </Stack>
                ) : loading ? (
                    <Stack alignItems="center" sx={{py: 4}}><CircularProgress /></Stack>
                ) : error ? (
                    <Alert severity="error">{error}</Alert>
                ) : routes.length === 0 ? (
                    <Typography color="text.secondary" sx={{py: 2}}>You have no routes yet.</Typography>
                ) : (
                    <List disablePadding>
                        {routes.map((route) => (
                            <ListItem key={route.id} divider sx={{px: 0}}>
                                <Stack spacing={0.5} sx={{overflowWrap: "anywhere"}}>
                                    <Typography variant="subtitle1">{route.startAddressName} to {route.endAddressName}</Typography>
                                    <Typography variant="body2">Departs: {formatDateTime(route.departureTime)}</Typography>
                                    <Typography variant="body2">Arrives: {formatDateTime(route.arrivalTime)}</Typography>
                                    <Typography variant="body2">Distance: {route.distance.toLocaleString(undefined, {maximumFractionDigits: 2})} km</Typography>
                                    <Typography variant="body2">Start coordinates: {route.startLatitude}, {route.startLongitude}</Typography>
                                    <Typography variant="body2">Destination coordinates: {route.endLatitude}, {route.endLongitude}</Typography>
                                    <Typography variant="body2" color="text.secondary">Route ID: {route.id}</Typography>
                                    <Stack direction="row" flexWrap="wrap" gap={1} sx={{mt: 1}}>
                                        <Button variant="outlined" onClick={() => setSelectedRoute(route)}>
                                            View recommended route
                                        </Button>
                                        <Button color="error" variant="outlined"
                                                aria-label={`Cancel route from ${route.startAddressName} to ${route.endAddressName}`}
                                                onClick={() => { setCancelError(""); setRouteToCancel(route); }}>
                                            Cancel route
                                        </Button>
                                    </Stack>
                                </Stack>
                            </ListItem>
                        ))}
                    </List>
                )}
            </DialogContent>
            <DialogActions>
                {selectedRoute && <Button onClick={() => setSelectedRoute(null)}>Back to routes</Button>}
                <Button onClick={onClose} disabled={routeToCancel !== null}>Close</Button>
            </DialogActions>
        </Dialog>
        <Dialog open={routeToCancel !== null} onClose={() => { if (!cancelling) setRouteToCancel(null); }}
                fullWidth maxWidth="xs" aria-labelledby="cancel-route-title">
            <DialogTitle id="cancel-route-title">Cancel route?</DialogTitle>
            <DialogContent>
                <Typography>
                    Cancel {routeToCancel?.startAddressName} to {routeToCancel?.endAddressName}?
                    This will also delete all reservations for this route.
                </Typography>
                {cancelError && <Alert severity="error" sx={{mt: 2}}>{cancelError}</Alert>}
            </DialogContent>
            <DialogActions>
                <Button onClick={() => setRouteToCancel(null)} disabled={cancelling}>Keep route</Button>
                <Button color="error" variant="contained" onClick={cancelRoute} disabled={cancelling}>
                    {cancelling ? <CircularProgress size={20} color="inherit" /> : "Cancel route"}
                </Button>
            </DialogActions>
        </Dialog>
        </>
    );
};
