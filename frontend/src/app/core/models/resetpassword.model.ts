export interface RequestPasswordResetResponse { ExpiresAt: string;}
export interface RequestPasswordResetRequest { Email: string;}


export interface ResetPasswordRequest {
  Token: string;
  Email: string;
  NewPassword: string;
}
