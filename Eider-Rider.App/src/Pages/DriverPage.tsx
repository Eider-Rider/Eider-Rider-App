import { Alert, Box, Button, CircularProgress, Paper, Stack, TextField, Typography } from "@mui/material";
import { useState, type FormEvent } from "react";
import { CircleMarker, MapContainer, TileLayer, Tooltip as MapTooltip, useMapEvents } from "react-leaflet";
import type { LatLng } from "leaflet";
import { ApiClient } from "../Helpers/ApiClient.ts";
import { EIDER_ROUTE_CREATE_URL } from "../Consts.ts";
import "leaflet/dist/leaflet.css";

// Coordinates are kept as strings so the number inputs stay freely editable.
// Range and "required" validation is done by the browser on form submit.
interface Point {
    latitude: string;
    longitude: string;
}

type PointToChoose = "start" | "end";

const wroclawCenter: [number, number] = [51.1079, 17.0385];
const emptyPoint: Point = { latitude: "", longitude: "" };

const createDefaultDateTime = (hoursFromNow: number) => {
    const date = new Date(Date.now() + hoursFromNow * 60 * 60 * 1000);
    date.setMinutes(date.getMinutes() - date.getTimezoneOffset());
    return date.toISOString().slice(0, 16);
};

const toPosition = (point: Point): [number, number] | null =>
    point.latitude && point.longitude ? [Number(point.latitude), Number(point.longitude)] : null;

const MapClickHandler = ({ onChoosePoint }: { onChoosePoint: (point: LatLng) => void }) => {
    useMapEvents({ click: (event) => onChoosePoint(event.latlng) });
    return null;
};

export const DriverPage = () => {
    const [start, setStart] = useState<Point>(emptyPoint);
    const [end, setEnd] = useState<Point>(emptyPoint);
    const [pointToChoose, setPointToChoose] = useState<PointToChoose>("start");
    const [startAddressName, setStartAddressName] = useState("");
    const [endAddressName, setEndAddressName] = useState("");
    const [departureTime, setDepartureTime] = useState(() => createDefaultDateTime(1));
    const [arrivalTime, setArrivalTime] = useState(() => createDefaultDateTime(2));
    const [loading, setLoading] = useState(false);
    const [error, setError] = useState("");
    const [createdRouteId, setCreatedRouteId] = useState<string | null>(null);

    const chooseMapPoint = ({ lat, lng }: LatLng) => {
        const point = { latitude: String(lat), longitude: String(lng) };
        if (pointToChoose === "start") {
            setStart(point);
        } else {
            setEnd(point);
        }
        setPointToChoose(pointToChoose === "start" ? "end" : "start");
        setCreatedRouteId(null);
    };

    const updateCoordinates = (target: PointToChoose, field: keyof Point, value: string) => {
        const setPoint = target === "start" ? setStart : setEnd;
        setPoint((current) => ({ ...current, [field]: value }));
        setCreatedRouteId(null);
    };

    const handleSubmit = async (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        setError("");
        setCreatedRouteId(null);

        if (!startAddressName.trim() || !endAddressName.trim()) {
            setError("Enter a name for both the starting point and destination.");
            return;
        }

        const departure = new Date(departureTime);
        const arrival = new Date(arrivalTime);
        if (arrival <= departure) {
            setError("Choose valid times, with arrival after departure.");
            return;
        }

        setLoading(true);
        try {
            const response = await ApiClient.post<string>(EIDER_ROUTE_CREATE_URL, {
                startAddressName: startAddressName.trim(),
                startLongitude: Number(start.longitude),
                startLatitude: Number(start.latitude),
                endAddressName: endAddressName.trim(),
                endLongitude: Number(end.longitude),
                endLatitude: Number(end.latitude),
                departureTime: departure.toISOString(),
                arrivalTime: arrival.toISOString(),
            });
            if (response.status >= 400) {
                setError(`Route creation failed (HTTP ${response.status}).`);
            } else {
                setCreatedRouteId(response.data);
            }
        } catch (requestError) {
            setError(requestError instanceof Error ? requestError.message : "Could not create the route.");
        } finally {
            setLoading(false);
        }
    };

    const startPosition = toPosition(start);
    const endPosition = toPosition(end);

    return (
        <Box sx={{ maxWidth: 1400, mx: "auto", p: { xs: 2, md: 3 } }}>
            <Stack spacing={0.5} sx={{ mb: 2 }}>
                <Typography component="h1" variant="h4">Create a route</Typography>
                <Typography color="text.secondary">Add your trip details and select its start and destination on the map.</Typography>
            </Stack>

            <Box sx={{ display: "grid", gridTemplateColumns: { xs: "1fr", md: "minmax(320px, 0.8fr) minmax(0, 1.2fr)" }, gap: 2, alignItems: "stretch" }}>
                <Paper component="form" onSubmit={handleSubmit} elevation={2} sx={{ p: { xs: 2, md: 3 } }}>
                    <Stack spacing={2}>
                        <Typography component="h2" variant="h6">Route details</Typography>
                        <Typography variant="body2" color="text.secondary">
                            Select the start point and destination on the map, or enter coordinates below.
                        </Typography>
                        <Stack direction="row" spacing={1}>
                            <Button fullWidth type="button" variant={pointToChoose === "start" ? "contained" : "outlined"} onClick={() => setPointToChoose("start")}>
                                Choose start
                            </Button>
                            <Button fullWidth type="button" variant={pointToChoose === "end" ? "contained" : "outlined"} onClick={() => setPointToChoose("end")}>
                                Choose destination
                            </Button>
                        </Stack>
                        <TextField required label="Start address/name" value={startAddressName} onChange={(event) => setStartAddressName(event.target.value)} />
                        <Stack direction="row" spacing={1}>
                            <TextField fullWidth required type="number" label="Start latitude" inputProps={{ step: "any", min: -90, max: 90 }}
                                       value={start.latitude} onChange={(event) => updateCoordinates("start", "latitude", event.target.value)} />
                            <TextField fullWidth required type="number" label="Start longitude" inputProps={{ step: "any", min: -180, max: 180 }}
                                       value={start.longitude} onChange={(event) => updateCoordinates("start", "longitude", event.target.value)} />
                        </Stack>
                        <TextField required label="Destination address/name" value={endAddressName} onChange={(event) => setEndAddressName(event.target.value)} />
                        <Stack direction="row" spacing={1}>
                            <TextField fullWidth required type="number" label="Destination latitude" inputProps={{ step: "any", min: -90, max: 90 }}
                                       value={end.latitude} onChange={(event) => updateCoordinates("end", "latitude", event.target.value)} />
                            <TextField fullWidth required type="number" label="Destination longitude" inputProps={{ step: "any", min: -180, max: 180 }}
                                       value={end.longitude} onChange={(event) => updateCoordinates("end", "longitude", event.target.value)} />
                        </Stack>
                        <TextField required type="datetime-local" label="Departure time" InputLabelProps={{ shrink: true }} value={departureTime} onChange={(event) => setDepartureTime(event.target.value)} />
                        <TextField required type="datetime-local" label="Arrival time" InputLabelProps={{ shrink: true }} value={arrivalTime} onChange={(event) => setArrivalTime(event.target.value)} />
                        {error && <Alert severity="error">{error}</Alert>}
                        {createdRouteId && <Alert severity="success">Route created successfully.</Alert>}
                        <Button type="submit" variant="contained" size="large" disabled={loading}>
                            {loading ? <CircularProgress size={24} color="inherit" /> : "Create route"}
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
                            {startPosition && (
                                <CircleMarker center={startPosition} pathOptions={{ color: "#1769aa", fillColor: "#2196f3", fillOpacity: 0.9 }}>
                                    <MapTooltip>Start</MapTooltip>
                                </CircleMarker>
                            )}
                            {endPosition && (
                                <CircleMarker center={endPosition} pathOptions={{ color: "#b3261e", fillColor: "#e53935", fillOpacity: 0.9 }}>
                                    <MapTooltip>Destination</MapTooltip>
                                </CircleMarker>
                            )}
                        </MapContainer>
                    </Box>
                </Paper>
            </Box>
        </Box>
    );
};