export interface RegisterClientRequest {
    email: string;
}

export interface ActivateClientRequest {
  activationToken: string;
  password: string;
}

export interface ActivateClientResponse {
  userId: number;
  accessToken: string;
  refreshToken: string;
}
