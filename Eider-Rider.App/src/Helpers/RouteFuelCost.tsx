import {Alert, CircularProgress, Stack, TextField, Typography} from "@mui/material";
import {useEffect, useState} from "react";
import {EIDER_CAR_CURRENT_URL} from "../Consts.ts";
import {ApiClient} from "./ApiClient.ts";
import {calculateFuelCostPerPerson} from "./FuelCost.ts";

interface CarConsumption {
    fuelConsumption: number;
}

export const RouteFuelCost = ({distance}: {distance: number}) => {
    const [consumption, setConsumption] = useState<number | null>(null);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");
    const [fuelPrice, setFuelPrice] = useState("");
    const [occupants, setOccupants] = useState("");

    useEffect(() => {
        const controller = new AbortController();
        const loadCar = async () => {
            try {
                const response = await ApiClient.get<CarConsumption>(EIDER_CAR_CURRENT_URL, {signal: controller.signal});
                if (controller.signal.aborted) return;
                if (response.status === 404) {
                    setError("Add a car in Car details to estimate fuel costs.");
                } else if (response.status >= 400) {
                    setError(`Could not load car details (HTTP ${response.status}).`);
                } else if (!Number.isFinite(response.data.fuelConsumption) || response.data.fuelConsumption <= 0) {
                    setError("Set a valid fuel consumption in Car details to estimate fuel costs.");
                } else {
                    setConsumption(response.data.fuelConsumption);
                }
            } catch (requestError) {
                if (!controller.signal.aborted) {
                    setError(requestError instanceof Error ? requestError.message : "Could not load car details.");
                }
            } finally {
                if (!controller.signal.aborted) setLoading(false);
            }
        };
        void loadCar();
        return () => controller.abort();
    }, []);

    const price = Number(fuelPrice);
    const people = Number(occupants);
    const priceInvalid = fuelPrice !== "" && (!Number.isFinite(price) || price < 0);
    const peopleInvalid = occupants !== "" && (!Number.isSafeInteger(people) || people < 1);
    const estimate = consumption !== null && fuelPrice !== "" && occupants !== ""
        ? calculateFuelCostPerPerson(distance, consumption, price, people)
        : null;

    return (
        <Stack spacing={2}>
            <Typography variant="h6">Estimated fuel cost</Typography>
            {loading ? <CircularProgress size={24} /> : error ? <Alert severity="error">{error}</Alert> : (
                <>
                    <Typography variant="body2" color="text.secondary">
                        Distance: {distance.toLocaleString(undefined, {maximumFractionDigits: 2})} km;
                        fuel consumption: {consumption} L/100 km.
                    </Typography>
                    <TextField type="number" label="Fuel price per litre" value={fuelPrice}
                               inputProps={{min: 0, step: "any"}} error={priceInvalid}
                               helperText={priceInvalid ? "Enter a non-negative fuel price." : "Use your preferred currency."}
                               onChange={(event) => setFuelPrice(event.target.value)} />
                    <TextField type="number" label="Total people in car" value={occupants}
                               inputProps={{min: 1, step: 1}} error={peopleInvalid}
                               helperText={peopleInvalid ? "Enter a positive whole number." : "Include the driver."}
                               onChange={(event) => setOccupants(event.target.value)} />
                    {estimate !== null ? (
                        <Typography>
                            = {estimate.toLocaleString(undefined, {minimumFractionDigits: 2, maximumFractionDigits: 2})} $ per person
                        </Typography>
                    ) : fuelPrice !== "" && occupants !== "" && !priceInvalid && !peopleInvalid ? (
                        <Alert severity="error">Unable to calculate the cost with these values.</Alert>
                    ) : null}
                </>
            )}
        </Stack>
    );
};
