import { Alert, Box, Button, CircularProgress, Dialog, DialogActions, DialogContent, DialogTitle, Paper, Stack, TextField, Typography } from "@mui/material";
import { useEffect, useState, type FormEvent } from "react";
import { MapContainer, TileLayer, CircleMarker, Polyline, Tooltip as MapTooltip, useMap, useMapEvents } from "react-leaflet";
import type { LatLng } from "leaflet";
import { ApiClient } from "../Helpers/ApiClient.ts";
import { EIDER_RESERVATION_CREATE_URL, EIDER_ROUTE_MATCH_URL } from "../Consts.ts";
import "leaflet/dist/leaflet.css";

// Coordinates are kept as strings so the number inputs stay freely editable.
// Range and "required" validation is done by the browser on form submit.
interface Point {
    latitude: string;
    longitude: string;
}

interface MatchedRoute {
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

type PointToChoose = "start" | "end";

const wroclawCenter: [number, number] = [51.1079, 17.0385];
const emptyPoint: Point = { latitude: "", longitude: "" };

const createDefaultArrivalTime = () => {
    const date = new Date(Date.now() + 60 * 60 * 1000);
    date.setMinutes(date.getMinutes() - date.getTimezoneOffset());
    return date.toISOString().slice(0, 16);
};

const formatDateTime = (value: string) => new Date(value).toLocaleString();

const toPosition = (point: Point): [number, number] | null =>
    point.latitude && point.longitude ? [Number(point.latitude), Number(point.longitude)] : null;

const errorMessage = (error: unknown, fallback: string) => error instanceof Error ? error.message : fallback;

const MapClickHandler = ({ onChoosePoint }: { onChoosePoint: (point: LatLng) => void }) => {
    useMapEvents({ click: (event) => onChoosePoint(event.latlng) });
    return null;
};

const MatchedRouteOnMap = ({ route }: { route: MatchedRoute }) => {
    const map = useMap();
    const start: [number, number] = [route.startLatitude, route.startLongitude];
    const end: [number, number] = [route.endLatitude, route.endLongitude];

    useEffect(() => {
        map.fitBounds([start, end], { padding: [40, 40], maxZoom: 15 });
        // eslint-disable-next-line react-hooks/exhaustive-deps
    }, [map, route.startLatitude, route.startLongitude, route.endLatitude, route.endLongitude]);

    return (
        <>
            <Polyline positions={[start, end]} pathOptions={{ color: "#315f56", weight: 5, opacity: 0.85 }} />
            <CircleMarker center={start} pathOptions={{ color: "#1769aa", fillColor: "#2196f3", fillOpacity: 1, radius: 8 }}>
                <MapTooltip permanent>Ride start</MapTooltip>
            </CircleMarker>
            <CircleMarker center={end} pathOptions={{ color: "#b3261e", fillColor: "#e53935", fillOpacity: 1, radius: 8 }}>
                <MapTooltip permanent>Ride destination</MapTooltip>
            </CircleMarker>
        </>
    );
};

const CoordinateFields = ({ point, onChange }: { point: Point; onChange: (field: keyof Point, value: string) => void }) => (
    <Stack direction="row" spacing={1}>
        <TextField fullWidth required type="number" label="Latitude" inputProps={{ step: "any", min: -90, max: 90 }}
                   value={point.latitude} onChange={(event) => onChange("latitude", event.target.value)} />
        <TextField fullWidth required type="number" label="Longitude" inputProps={{ step: "any", min: -180, max: 180 }}
                   value={point.longitude} onChange={(event) => onChange("longitude", event.target.value)} />
    </Stack>
);

export const PassengerPage = () => {
    const [start, setStart] = useState<Point>(emptyPoint);
    const [end, setEnd] = useState<Point>(emptyPoint);
    const [pointToChoose, setPointToChoose] = useState<PointToChoose>("start");
    const [searchRadiusMeters, setSearchRadiusMeters] = useState(1000);
    const [arrivalTime, setArrivalTime] = useState(createDefaultArrivalTime);
    const [loading, setLoading] = useState(false);
    const [error, setError] = useState("");
    const [route, setRoute] = useState<MatchedRoute | null>(null);
    const [noRouteFound, setNoRouteFound] = useState(false);
    const [reservationLoading, setReservationLoading] = useState(false);
    const [reservationError, setReservationError] = useState("");
    const [reservationCreated, setReservationCreated] = useState(false);

    const resetResult = () => {
        setRoute(null);
        setNoRouteFound(false);
        setReservationCreated(false);
    };

    const chooseMapPoint = ({ lat, lng }: LatLng) => {
        const point = { latitude: String(lat), longitude: String(lng) };
        if (pointToChoose === "start") {
            setStart(point);
        } else {
            setEnd(point);
        }
        setPointToChoose(pointToChoose === "start" ? "end" : "start");
        resetResult();
    };

    const updateCoordinates = (target: PointToChoose, field: keyof Point, value: string) => {
        const setPoint = target === "start" ? setStart : setEnd;
        setPoint((current) => ({ ...current, [field]: value }));
        resetResult();
    };

    const handleSubmit = async (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        setError("");
        setReservationError("");
        resetResult();
        setLoading(true);

        try {
            const response = await ApiClient.post<MatchedRoute>(EIDER_ROUTE_MATCH_URL, {
                startLongitude: Number(start.longitude),
                startLatitude: Number(start.latitude),
                endLongitude: Number(end.longitude),
                endLatitude: Number(end.latitude),
                searchRadiusMeters,
                arrivalTime: new Date(arrivalTime).toISOString(),
            });
            if (response.status === 204) {
                setNoRouteFound(true);
            } else if (response.status >= 400) {
                setError(`Route search failed (HTTP ${response.status}).`);
            } else {
                setRoute(response.data);
            }
        } catch (requestError) {
            setError(errorMessage(requestError, "Could not search for a route."));
        } finally {
            setLoading(false);
        }
    };

    const reserveMatchedRoute = async () => {
        if (!route) {
            return;
        }

        setReservationLoading(true);
        setReservationError("");

        try {
            const response = await ApiClient.post<string>(EIDER_RESERVATION_CREATE_URL, {
                routeId: route.id,
                pickupLongitude: Number(start.longitude),
                pickupLatitude: Number(start.latitude),
                dropOffLongitude: Number(end.longitude),
                dropOffLatitude: Number(end.latitude),
            });
            if (response.status >= 400) {
                setReservationError(`Could not create the reservation (HTTP ${response.status}).`);
            } else {
                setReservationCreated(true);
            }
        } catch (requestError) {
            setReservationError(errorMessage(requestError, "Could not create the reservation."));
        } finally {
            setReservationLoading(false);
        }
    };

    const declineMatchedRoute = () => {
        setRoute(null);
        setReservationError("");
    };

    const startPosition = toPosition(start);
    const endPosition = toPosition(end);

    return (
        <Box sx={{ maxWidth: 1400, mx: "auto", p: { xs: 2, md: 3 } }}>
            <Stack spacing={0.5} sx={{ mb: 2 }}>
                <Typography component="h1" variant="h4">Find a ride</Typography>
                <Typography color="text.secondary">Choose where you want to go and when you need to arrive.</Typography>
            </Stack>

            <Box sx={{ display: "grid", gridTemplateColumns: { xs: "1fr", md: "minmax(320px, 0.8fr) minmax(0, 1.2fr)" }, gap: 2, alignItems: "stretch" }}>
                <Paper component="form" onSubmit={handleSubmit} elevation={2} sx={{ p: { xs: 2, md: 3 } }}>
                    <Stack spacing={2}>
                        <Typography component="h2" variant="h6">Trip details</Typography>
                        <Typography variant="body2" color="text.secondary">
                            Select the start point and destination on the map, or enter coordinates below.
                        </Typography>
                        <Stack direction="row" spacing={1}>
                            <Button fullWidth variant={pointToChoose === "start" ? "contained" : "outlined"} onClick={() => setPointToChoose("start")} type="button">
                                Choose start
                            </Button>
                            <Button fullWidth variant={pointToChoose === "end" ? "contained" : "outlined"} onClick={() => setPointToChoose("end")} type="button">
                                Choose destination
                            </Button>
                        </Stack>
                        <Typography variant="subtitle2">Starting point</Typography>
                        <CoordinateFields point={start} onChange={(field, value) => updateCoordinates("start", field, value)} />
                        <Typography variant="subtitle2">Destination</Typography>
                        <CoordinateFields point={end} onChange={(field, value) => updateCoordinates("end", field, value)} />
                        <TextField
                            required
                            type="number"
                            label="Search radius (meters)"
                            inputProps={{ min: 1, step: 1 }}
                            value={searchRadiusMeters}
                            onChange={(event) => setSearchRadiusMeters(Number(event.target.value))}
                        />
                        <TextField
                            required
                            type="datetime-local"
                            label="Arrive by"
                            InputLabelProps={{ shrink: true }}
                            value={arrivalTime}
                            onChange={(event) => setArrivalTime(event.target.value)}
                        />
                        {error && <Alert severity="error">{error}</Alert>}
                        {noRouteFound && <Alert severity="info">No matching ride was found. Try a larger search radius or a different arrival time.</Alert>}
                        <Button type="submit" variant="contained" size="large" disabled={loading}>
                            {loading ? <CircularProgress size={24} color="inherit" /> : "Find a ride"}
                        </Button>
                    </Stack>
                </Paper>

                <Paper elevation={2} sx={{ p: { xs: 1, md: 2 }, minHeight: { xs: 400, md: 600 }, display: "flex", flexDirection: "column" }}>
                    <Stack direction="row" justifyContent="space-between" alignItems="center" sx={{ px: 1, pb: 1 }}>
                        <Typography component="h2" variant="h6">Choose points on the map</Typography>
                        <Typography variant="body2" color="text.secondary">Next: {pointToChoose === "start" ? "start" : "destination"}</Typography>
                    </Stack>
                    <Box sx={{ flex: 1, minHeight: 350, overflow: "hidden", borderRadius: 1 }}>
                        <MapContainer center={wroclawCenter} zoom={13} scrollWheelZoom style={{ height: "100%", minHeight: 350, width: "100%" }}>
                            <TileLayer
                                attribution='&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors'
                                url="https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png"
                            />
                            <MapClickHandler onChoosePoint={chooseMapPoint} />
                            {route && <MatchedRouteOnMap route={route} />}
                            {startPosition && (
                                <CircleMarker center={startPosition} pathOptions={{ color: "#1769aa", fillColor: "#2196f3", fillOpacity: 0.9 }}>
                                    <MapTooltip>Start</MapTooltip>
                                </CircleMarker>
                            )}
                            {endPosition && (
                                <CircleMarker center={endPosition} pathOptions={{ color: "#b3261e", fillColor: "#e53935", fillOpacity: 0.9 }} />
                            )}
                        </MapContainer>
                    </Box>
                </Paper>
            </Box>

            <Dialog open={route !== null && !reservationCreated} onClose={declineMatchedRoute} aria-labelledby="reservation-offer-title">
                <DialogTitle id="reservation-offer-title">Ride found</DialogTitle>
                <DialogContent>
                    {route && (
                        <Stack spacing={0.5}>
                            <Typography>{route.startAddressName} to {route.endAddressName}</Typography>
                            <Typography variant="body2" color="text.secondary">
                                Departs {formatDateTime(route.departureTime)} · Arrives {formatDateTime(route.arrivalTime)}
                            </Typography>
                        </Stack>
                    )}
                    {reservationError && <Alert severity="error" sx={{ mt: 2 }}>{reservationError}</Alert>}
                </DialogContent>
                <DialogActions>
                    <Button onClick={declineMatchedRoute} disabled={reservationLoading} color="inherit">Decline offer</Button>
                    <Button onClick={reserveMatchedRoute} disabled={reservationLoading} variant="contained">
                        {reservationLoading ? <CircularProgress size={20} color="inherit" /> : "Reserve ride"}
                    </Button>
                </DialogActions>
            </Dialog>
            {reservationCreated && (
                <Alert severity="success" sx={{ mt: 2 }}>
                    Reservation submitted. It is pending driver confirmation.
                </Alert>
            )}
        </Box>
    );
};