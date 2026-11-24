import {Alert, Button, CircularProgress, Dialog, DialogActions, DialogContent, DialogTitle, Stack, TextField} from "@mui/material";
import {useEffect, useState, type FormEvent} from "react";
import {EIDER_CAR_CREATE_URL, EIDER_CAR_CURRENT_URL, EIDER_CAR_UPDATE_URL} from "../Consts.ts";
import {ApiClient} from "./ApiClient.ts";

interface Car {
    name: string;
    registrationNumber: string;
    seats: number;
    fuelConsumption: number;
}

export const CarDetailsDialog = ({onClose}: {onClose: () => void}) => {
    const [loading, setLoading] = useState(true);
    const [saving, setSaving] = useState(false);
    const [hasCar, setHasCar] = useState(false);
    const [loadError, setLoadError] = useState("");
    const [saveError, setSaveError] = useState("");
    const [saved, setSaved] = useState(false);
    const [name, setName] = useState("");
    const [registrationNumber, setRegistrationNumber] = useState("");
    const [seats, setSeats] = useState("");
    const [fuelConsumption, setFuelConsumption] = useState("");

    useEffect(() => {
        const controller = new AbortController();
        const loadCar = async () => {
            try {
                const response = await ApiClient.get<Car>(EIDER_CAR_CURRENT_URL, {signal: controller.signal});
                if (controller.signal.aborted) return;
                if (response.status === 404) {
                    setHasCar(false);
                } else if (response.status >= 400) {
                    setLoadError(`Could not load car details (HTTP ${response.status}).`);
                } else {
                    setHasCar(true);
                    setName(response.data.name);
                    setRegistrationNumber(response.data.registrationNumber);
                    setSeats(String(response.data.seats));
                    setFuelConsumption(String(response.data.fuelConsumption));
                }
            } catch (error) {
                if (!controller.signal.aborted) {
                    setLoadError(error instanceof Error ? error.message : "Could not load car details.");
                }
            } finally {
                if (!controller.signal.aborted) setLoading(false);
            }
        };
        void loadCar();
        return () => controller.abort();
    }, []);

    const saveCar = async (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        setSaveError("");
        setSaved(false);
        if (!name.trim() || !registrationNumber.trim()) {
            setSaveError("Enter the car name and registration number.");
            return;
        }
        const seatCount = Number(seats);
        const consumption = Number(fuelConsumption);
        if (!Number.isSafeInteger(seatCount) || seatCount < 1 || !Number.isFinite(consumption) || consumption <= 0) {
            setSaveError("Enter a positive number of seats and fuel consumption.");
            return;
        }
        setSaving(true);
        const car: Car = {
            name: name.trim(),
            registrationNumber: registrationNumber.trim(),
            seats: seatCount,
            fuelConsumption: consumption,
        };
        try {
            const response = hasCar
                ? await ApiClient.put(EIDER_CAR_UPDATE_URL, car)
                : await ApiClient.post(EIDER_CAR_CREATE_URL, car);
            if (response.status >= 400) {
                setSaveError(`Could not save car details (HTTP ${response.status}).`);
            } else {
                setHasCar(true);
                setSaved(true);
            }
        } catch (error) {
            setSaveError(error instanceof Error ? error.message : "Could not save car details.");
        } finally {
            setSaving(false);
        }
    };

    return (
        <Dialog open onClose={() => { if (!saving) onClose(); }} fullWidth maxWidth="sm" aria-labelledby="car-details-title">
            <DialogTitle id="car-details-title">Car details</DialogTitle>
            <form onSubmit={saveCar}>
                <DialogContent>
                    {loading ? (
                        <Stack alignItems="center" sx={{py: 4}}><CircularProgress /></Stack>
                    ) : loadError ? (
                        <Alert severity="error">{loadError}</Alert>
                    ) : (
                        <Stack spacing={2} sx={{pt: 1}}>
                            {!hasCar && <Alert severity="info">You have not added a car yet.</Alert>}
                            <TextField required disabled={saving} label="Make and model" value={name} onChange={(event) => { setName(event.target.value); setSaved(false); }} />
                            <TextField required disabled={saving} label="Registration number" value={registrationNumber} onChange={(event) => { setRegistrationNumber(event.target.value); setSaved(false); }} />
                            <TextField required disabled={saving} type="number" label="Seats" inputProps={{min: 1, step: 1}} value={seats} onChange={(event) => { setSeats(event.target.value); setSaved(false); }} />
                            <TextField required disabled={saving} type="number" label="Fuel consumption (L/100 km)" inputProps={{min: 0, step: "any"}} value={fuelConsumption} onChange={(event) => { setFuelConsumption(event.target.value); setSaved(false); }} />
                            {saveError && <Alert severity="error">{saveError}</Alert>}
                            {saved && <Alert severity="success">Car details saved.</Alert>}
                        </Stack>
                    )}
                </DialogContent>
                <DialogActions>
                    <Button type="button" onClick={onClose} disabled={saving}>Close</Button>
                    {!loading && !loadError && (
                        <Button type="submit" variant="contained" disabled={saving}>
                            {saving ? <CircularProgress size={20} color="inherit" /> : "Save"}
                        </Button>
                    )}
                </DialogActions>
            </form>
        </Dialog>
    );
};
