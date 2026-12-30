export interface UserProfile {
  userId: number;
  email: string;
  displayName: string | null;
  status: string;
  mfaEnabled: boolean;
  createdAt: string;
  modifiedAt: string | null;
  groupId: number;
}

export interface UpdateProfileRequest {
  displayName: string;
}

export interface ChangePasswordRequest {
  currentPassword: string;
  newPassword: string;
  confirmNewPassword: string;
}

export interface GeneralResponse {
  message: string;
}

// ── MFA ───────────────────────────────────────────────────────────────────────

export interface MfaSetupResponse {
  secretKey: string;
  qrCodeUri: string;
}

export interface EnableMfaRequest {
  totpCode: string;
}

export interface DisableMfaRequest {
  password: string;
}
