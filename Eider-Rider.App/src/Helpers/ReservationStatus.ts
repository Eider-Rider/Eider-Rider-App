export const ReservationStatus = {
    Pending: 0,
    Accepted: 1,
    Completed: 2,
    Cancelled: 3,
} as const;

export const reservationStatus = (status: number) => {
    switch (status) {
        case ReservationStatus.Pending: return "Pending";
        case ReservationStatus.Accepted: return "Accepted";
        case ReservationStatus.Completed: return "Completed";
        case ReservationStatus.Cancelled: return "Cancelled";
        default: return "Unknown";
    }
};
