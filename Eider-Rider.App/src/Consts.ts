export const API_URL = "https://localhost:7199";
export const EIDER_USER_LOGIN_URL = "/users/login" as const;
export const EIDER_USER_REGISTER_PASSENGER_URL = "/users/register/user" as const;
export const EIDER_USER_REGISTER_DRIVER_URL = "/users/register/driver" as const;
export const EIDER_USER_REFRESH_TOKEN_URL = "/users/token/refresh" as const;

export const EIDER_CAR_CREATE_URL = "/car/create" as const;
export const EIDER_CAR_CURRENT_URL = "/car/" as const;
export const EIDER_CAR_UPDATE_URL = "/car/update" as const;

export const EIDER_ROUTE_CREATE_URL = "/routes/create" as const;
export const EIDER_ROUTE_MATCH_URL = "/routes/match" as const;
export const EIDER_ROUTE_CURRENT_URL = "/routes/" as const;
export const EIDER_ROUTE_PATH_URL = "/routes/path" as const;
export const EIDER_ROUTE_CANCEL_URL = "/routes/cancel/{routeId}" as const;

export const EIDER_RESERVATION_GET_BY_ROUTE_URL = "/reservations/get/{routeId:Guid}" as const;
export const EIDER_RESERVATION_MINE_URL = "/reservations/mine" as const;
export const EIDER_RESERVATION_CREATE_URL = "/reservations/create" as const;
export const EIDER_RESERVATION_UPDATE_URL = "/reservations/update" as const;
export const EIDER_RESERVATION_DELETE_URL = "/reservations/delete/{reservationId:Guid}" as const;