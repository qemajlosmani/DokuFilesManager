export interface RefreshTokenRequest { refreshToken: string; }
export interface RefreshTokenResponse { accessToken: string; refreshToken: string; expiresAtUtc: string; }

export interface ResendActivationRequest { email: string; clientId?: string; }
export interface ResendActivationResponse { sent: boolean; }

export interface LoginResponse {
  userId: number;
  requiresMfa: boolean;
  mfaTicket: string | null;
  mfaExpiresAt: string | null;
  accessToken: string | null;
  expiresAt: string | null;
  displayName: string | null;
  email: string | null;
}


export interface RefreshResponse {
  accessToken: string;
  //refreshToken: string;
  expiresAt: string;
}
