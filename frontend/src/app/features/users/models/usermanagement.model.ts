export type UserStatus = 1 | 2 | 3;

export interface UserListItem {
  userId: number;
  email: string;
  displayName?: string;
  status: UserStatus;
  groupId: number;
  lockedUntil?: string;
  mfaEnabled: boolean;
  createdAt: string;
  modifiedAt?: string;
}

export interface InviteUserRequest {
  email: string;
}

export interface UpdateUserRequest {
  displayName?: string;
  status?: string;
  groupId?: number;
}

export interface LockUserRequest {
  lockUntil?: string | null;
  reason?: string;
}
