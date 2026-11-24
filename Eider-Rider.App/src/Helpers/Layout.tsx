import {Alert, AppBar, Box, Button, CircularProgress, Dialog, DialogContent, DialogTitle, IconButton, List, ListItem, ListItemText, Stack, Toolbar, Tooltip, Typography} from "@mui/material";
import {useState} from "react";
import MenuBookOutlinedIcon from "@mui/icons-material/MenuBookOutlined";
import DirectionsCarOutlinedIcon from "@mui/icons-material/DirectionsCarOutlined";
import RouteOutlinedIcon from "@mui/icons-material/RouteOutlined";
import {Link, Outlet, useLocation} from "react-router";
import {useAuth} from "../Auth/UseAuth.ts";
import {ApiClient} from "./ApiClient.ts";
import {ReservationStatus} from "./ReservationStatus.ts";
import {CarDetailsDialog} from "./CarDetailsDialog.tsx";
import {DriverRoutesDialog} from "./DriverRoutesDialog.tsx";
import {DriverReservationsDialog} from "./DriverReservationsDialog.tsx";
import {reservationStatus} from "./ReservationStatus.ts";
import {EIDER_RESERVATION_DELETE_URL, EIDER_RESERVATION_MINE_URL} from "../Consts.ts";

interface PassengerReservation {
    reservationId: string;
    status: number;
    routeStartAddressName: string;
    routeEndAddressName: string;
    departureTime: string;
    arrivalTime: string;
    driverPhoneNumber: string | null;
}

const formatDateTime = (value: string) => new Date(value).toLocaleString();

export const Layout = () => {
    const {isAuthenticated, logout} = useAuth();
    const [reservationsOpen, setReservationsOpen] = useState(false);
    const [reservations, setReservations] = useState<PassengerReservation[]>([]);
    const [reservationsLoading, setReservationsLoading] = useState(false);
    const [reservationsError, setReservationsError] = useState("");
    const [deleteError, setDeleteError] = useState("");
    const [deletingReservationId, setDeletingReservationId] = useState<string | null>(null);
    const [carDetailsOpen, setCarDetailsOpen] = useState(false);
    const [driverRoutesOpen, setDriverRoutesOpen] = useState(false);
    const [driverReservationsOpen, setDriverReservationsOpen] = useState(false);
    const currentPath = useLocation().pathname;
    const isPassengerPage = currentPath === "/Passenger";
    const isDriverPage = currentPath === "/Driver";

    const openPassengerReservations = async () => {
        setReservationsOpen(true);
        setReservationsLoading(true);
        setReservationsError("");
        setDeleteError("");
        try {
            const response = await ApiClient.get<PassengerReservation[]>(EIDER_RESERVATION_MINE_URL);
            if (response.status >= 400) {
                setReservationsError(`Could not load reservations (HTTP ${response.status}).`);
                return;
            }
            setReservations(response.data ?? []);
        } catch (requestError) {
            setReservationsError(requestError instanceof Error ? requestError.message : "Could not load reservations.");
        } finally {
            setReservationsLoading(false);
        }
    };

    const deleteReservation = async (reservationId: string) => {
        setDeletingReservationId(reservationId);
        setDeleteError("");
        try {
            const url = EIDER_RESERVATION_DELETE_URL.replace("{reservationId:Guid}", encodeURIComponent(reservationId));
            const response = await ApiClient.delete(url);
            if (response.status >= 400) {
                setDeleteError(`Could not cancel the reservation (HTTP ${response.status}).`);
                return;
            }
            setReservations((current) => current.filter((reservation) => reservation.reservationId !== reservationId));
        } catch (requestError) {
            setDeleteError(requestError instanceof Error ? requestError.message : "Could not cancel the reservation.");
        } finally {
            setDeletingReservationId(null);
        }
    };

    return (
        <Box sx={{minHeight: "100vh", backgroundColor: "#fff"}}>
            <AppBar position="static" sx={{
                backgroundColor: "#315f56",
                color: "#fff",
                boxShadow: "none",
                borderBottom: "1px solid #284f47"
            }}>
                <Toolbar sx={{justifyContent: "space-between"}}>
                    {isPassengerPage ? (
                        <Tooltip title="My reservations">
                            <IconButton color="inherit" aria-label="Reservations" onClick={openPassengerReservations}>
                                <MenuBookOutlinedIcon />
                            </IconButton>
                        </Tooltip>
                    ) : isDriverPage ? (
                        <Box sx={{ display: "flex", alignItems: "center", gap: 1 }}>
                            <Tooltip title="Reservations for your routes">
                                <IconButton color="inherit" aria-label="Reservations" onClick={() => setDriverReservationsOpen(true)}>
                                    <MenuBookOutlinedIcon />
                                </IconButton>
                            </Tooltip>
                            <Tooltip title="Car details">
                                <IconButton color="inherit" aria-label="Car details" onClick={() => setCarDetailsOpen(true)}>
                                    <DirectionsCarOutlinedIcon />
                                </IconButton>
                            </Tooltip>
                            <Tooltip title="Your routes">
                                <IconButton color="inherit" aria-label="Your routes" onClick={() => setDriverRoutesOpen(true)}>
                                    <RouteOutlinedIcon />
                                </IconButton>
                            </Tooltip>
                        </Box>
                    ) : (
                        <Button component={Link} to="/" color="inherit" sx={{textTransform: "none"}}>
                            <Typography variant="h6">Eider Rider</Typography>
                        </Button>
                    )}
                    {isAuthenticated ? (
                        <Button color="inherit" onClick={logout}>Logout</Button>
                    ) : (
                        <Button component={Link} to="/Login" color="inherit">Login</Button>
                    )}
                </Toolbar>
            </AppBar>
            <main>
                <Outlet/>
            </main>
            {carDetailsOpen && isDriverPage && isAuthenticated && <CarDetailsDialog onClose={() => setCarDetailsOpen(false)} />}
            {driverRoutesOpen && isDriverPage && isAuthenticated && <DriverRoutesDialog onClose={() => setDriverRoutesOpen(false)} />}
            {driverReservationsOpen && isDriverPage && isAuthenticated && <DriverReservationsDialog onClose={() => setDriverReservationsOpen(false)} />}
            <Dialog open={reservationsOpen} onClose={() => {
                if (!deletingReservationId) setReservationsOpen(false);
            }} fullWidth maxWidth="sm">
                <DialogTitle>My reservations</DialogTitle>
                <DialogContent>
                    {deleteError && <Alert severity="error" sx={{mb: 2}}>{deleteError}</Alert>}
                    {reservationsLoading ? (
                        <Stack alignItems="center" sx={{py: 4}}><CircularProgress /></Stack>
                    ) : reservationsError ? (
                        <Alert severity="error">{reservationsError}</Alert>
                    ) : reservations.length === 0 ? (
                        <Typography color="text.secondary" sx={{py: 2}}>You have no reservations yet.</Typography>
                    ) : (
                        <List disablePadding>
                            {reservations.map((reservation) => (
                                <ListItem key={reservation.reservationId} divider alignItems="flex-start">
                                    <ListItemText
                                        primary={`${reservation.routeStartAddressName} to ${reservation.routeEndAddressName}`}
                                        secondary={
                                            <>
                                                <Typography component="span" variant="body2" display="block">
                                                    {formatDateTime(reservation.departureTime)} – {formatDateTime(reservation.arrivalTime)}
                                                </Typography>
                                                <Typography component="span" variant="body2" color="text.secondary">
                                                    Status: {reservationStatus(reservation.status)}
                                                </Typography>
                                                {reservation.status === ReservationStatus.Accepted && reservation.driverPhoneNumber && (
                                                    <Typography component="span" variant="body2" display="block">
                                                        Driver phone: <a href={`tel:${reservation.driverPhoneNumber}`}>{reservation.driverPhoneNumber}</a>
                                                    </Typography>
                                                )}
                                            </>
                                        }
                                    />
                                    <Button
                                        color="error"
                                        disabled={deletingReservationId !== null}
                                        onClick={() => deleteReservation(reservation.reservationId)}
                                        aria-label={`Cancel reservation from ${reservation.routeStartAddressName} to ${reservation.routeEndAddressName}`}
                                    >
                                        {deletingReservationId === reservation.reservationId
                                            ? <CircularProgress size={20} color="inherit" />
                                            : "Cancel"}
                                    </Button>
                                </ListItem>
                            ))}
                        </List>
                    )}
                </DialogContent>
            </Dialog>
        </Box>
    );
};
