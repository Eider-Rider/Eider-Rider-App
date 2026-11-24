export const calculateFuelCostPerPerson = (
    distanceKm: number,
    consumptionPer100Km: number,
    pricePerLitre: number,
    occupants: number,
): number | null => {
    if (!Number.isFinite(distanceKm) || distanceKm < 0 ||
        !Number.isFinite(consumptionPer100Km) || consumptionPer100Km <= 0 ||
        !Number.isFinite(pricePerLitre) || pricePerLitre < 0 ||
        !Number.isSafeInteger(occupants) || occupants < 1) {
        return null;
    }

    const cost = (distanceKm / 100) * consumptionPer100Km * pricePerLitre / occupants;
    return Number.isFinite(cost) ? cost : null;
};
