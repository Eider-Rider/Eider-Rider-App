import {Alert, Button, CircularProgress, Dialog, DialogActions, DialogContent, DialogTitle, List, ListItem, MenuItem, Stack, TextField, Typography} from "@mui/material";
import {useEffect, useState} from "react";
import {EIDER_RESERVATION_GET_BY_ROUTE_URL, EIDER_RESERVATION_UPDATE_URL, EIDER_ROUTE_CURRENT_URL} from "../Consts.ts";
import {ApiClient} from "./ApiClient.ts";
import {ReservationStatus, reservationStatus} from "./ReservationStatus.ts";

type DriverReservationStatus = typeof ReservationStatus.Accepted | typeof ReservationStatus.Completed | typeof ReservationStatus.Cancelled;

interface Route {
    id: string;
    startAddressName: string;
    endAddressName: string;
    departureTime: string;
}

interface Reservation {
    reservationId: string;
    status: number;
    pickupLatitude: number;
    pickupLongitude: number;
    dropOffLatitude: number;
    dropOffLongitude: number;
}

export const DriverReservationsDialog = ({onClose}: {onClose: () => void}) => {
    const [routes, setRoutes] = useState<Route[]>([]);
    const [routesLoading, setRoutesLoading] = useState(true);
    const [routesError, setRoutesError] = useState("");
    const [selectedRouteId, setSelectedRouteId] = useState("");
    const [reservations, setReservations] = useState<Reservation[]>([]);
    const [reservationsLoading, setReservationsLoading] = useState(false);
    const [reservationsError, setReservationsError] = useState("");
    const [updatingReservationId, setUpdatingReservationId] = useState<string | null>(null);
    const [updateError, setUpdateError] = useState("");

    useEffect(() => {
        const controller = new AbortController();
        const loadRoutes = async () => {
            try {
                const response = await ApiClient.get<Route[]>(EIDER_ROUTE_CURRENT_URL, {signal: controller.signal});
                if (controller.signal.aborted) return;
                if (response.status >= 400) {
                    setRoutesError(`Could not load your routes (HTTP ${response.status}).`);
                } else {
                    setRoutes(response.data);
                }
            } catch (error) {
                if (!controller.signal.aborted) {
                    setRoutesError(error instanceof Error ? error.message : "Could not load your routes.");
                }
            } finally {
                if (!controller.signal.aborted) setRoutesLoading(false);
            }
        };
        void loadRoutes();
        return () => controller.abort();
    }, []);

    useEffect(() => {
        if (!selectedRouteId) return;
        const controller = new AbortController();
        const loadReservations = async () => {
            setReservationsLoading(true);
            setReservationsError("");
            try {
                const url = EIDER_RESERVATION_GET_BY_ROUTE_URL.replace("{routeId:Guid}", encodeURIComponent(selectedRouteId));
                const response = await ApiClient.get<Reservation[]>(url, {signal: controller.signal});
                if (controller.signal.aborted) return;
                if (response.status >= 400) {
                    setReservationsError(`Could not load reservations (HTTP ${response.status}).`);
                } else {
                    setReservations(response.data);
                }
            } catch (error) {
                if (!controller.signal.aborted) {
                    setReservationsError(error instanceof Error ? error.message : "Could not load reservations.");
                }
            } finally {
                if (!controller.signal.aborted) setReservationsLoading(false);
            }
        };
        void loadReservations();
        return () => controller.abort();
    }, [selectedRouteId]);

    const updateStatus = async (reservation: Reservation, status: DriverReservationStatus) => {
        setUpdatingReservationId(reservation.reservationId);
        setUpdateError("");
        try {
            const response = await ApiClient.post<string>(EIDER_RESERVATION_UPDATE_URL, {
                ...reservation,
                status,
            });
            if (response.status >= 400) {
                setUpdateError(typeof response.data === "string" && response.data
                    ? response.data
                    : `Could not update the reservation (HTTP ${response.status}).`);
                return;
            }
            setReservations((current) => current.map((item) =>
                item.reservationId === reservation.reservationId ? {...item, status} : item));
        } catch (error) {
            setUpdateError(error instanceof Error ? error.message : "Could not update the reservation.");
        } finally {
            setUpdatingReservationId(null);
        }
    };

    return (
        <Dialog open onClose={() => { if (!updatingReservationId) onClose(); }} fullWidth maxWidth="sm" aria-labelledby="driver-reservations-title">
            <DialogTitle id="driver-reservations-title">Reservations for your routes</DialogTitle>
            <DialogContent>
                {routesLoading ? (
                    <Stack alignItems="center" sx={{py: 4}}><CircularProgress /></Stack>
                ) : routesError ? (
                    <Alert severity="error">{routesError}</Alert>
                ) : routes.length === 0 ? (
                    <Typography color="text.secondary" sx={{py: 2}}>You have no routes yet.</Typography>
                ) : (
                    <Stack spacing={2} sx={{pt: 1}}>
                        <TextField select fullWidth disabled={updatingReservationId !== null} label="Route" value={selectedRouteId} onChange={(event) => {
                            setReservations([]);
                            setReservationsError("");
                            setUpdateError("");
                            setReservationsLoading(true);
                            setSelectedRouteId(event.target.value);
                        }}>
                            {routes.map((route) => (
                                <MenuItem key={route.id} value={route.id}>
                                    {route.startAddressName} to {route.endAddressName} — {new Date(route.departureTime).toLocaleString()}
                                </MenuItem>
                            ))}
                        </TextField>
                        {updateError && <Alert severity="error">{updateError}</Alert>}
                        {!selectedRouteId ? (
                            <Typography color="text.secondary">Choose a route to see its reservations.</Typography>
                        ) : reservationsLoading ? (
                            <Stack alignItems="center" sx={{py: 4}}><CircularProgress /></Stack>
                        ) : reservationsError ? (
                            <Alert severity="error">{reservationsError}</Alert>
                        ) : reservations.length === 0 ? (
                            <Typography color="text.secondary">There are no reservations for this route.</Typography>
                        ) : (
                            <List disablePadding>
                                {reservations.map((reservation) => (
                                    <ListItem key={reservation.reservationId} divider sx={{px: 0}}>
                                        <Stack spacing={0.5} sx={{overflowWrap: "anywhere"}}>
                                            <Typography variant="subtitle1">Status: {reservationStatus(reservation.status)}</Typography>
                                            <Typography variant="body2">Pickup coordinates: {reservation.pickupLatitude}, {reservation.pickupLongitude}</Typography>
                                            <Typography variant="body2">Drop-off coordinates: {reservation.dropOffLatitude}, {reservation.dropOffLongitude}</Typography>
                                            <Typography variant="body2" color="text.secondary">Reservation ID: {reservation.reservationId}</Typography>
                                            <Stack direction="row" flexWrap="wrap" gap={1} sx={{pt: 1}}>
                                                {([ReservationStatus.Accepted, ReservationStatus.Completed, ReservationStatus.Cancelled] as const).map((status) => (
                                                    <Button
                                                        key={status}
                                                        size="small"
                                                        variant="outlined"
                                                        color={status === ReservationStatus.Cancelled ? "error" : "primary"}
                                                        disabled={updatingReservationId !== null || reservation.status === status}
                                                        aria-label={`${reservationStatus(status)} reservation ${reservation.reservationId}`}
                                                        onClick={() => updateStatus(reservation, status)}
                                                    >
                                                        {reservationStatus(status)}
                                                    </Button>
                                                ))}
                                                {updatingReservationId === reservation.reservationId && <CircularProgress size={20} />}
                                            </Stack>
                                        </Stack>
                                    </ListItem>
                                ))}
                            </List>
                        )}
                    </Stack>
                )}
            </DialogContent>
            <DialogActions><Button onClick={onClose} disabled={updatingReservationId !== null}>Close</Button></DialogActions>
        </Dialog>
    );
};
