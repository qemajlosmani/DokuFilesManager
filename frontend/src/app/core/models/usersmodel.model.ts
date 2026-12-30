export enum UserStatus {
  Active = 1,
  Suspended = 2,
  Deleted = 3
}
export interface UserListResponse {
  userId: number;
  email: string;
  displayName?: string;
  status: UserStatus;
  createdAt?: Date;
}
export interface UserResponse {
  userId: number;
  email: string;
  displayName?: string;
  status: UserStatus;
  language?: string;
  mfaEnabled?: boolean;
  failedLoginCount: number;
  lockedUntil: Date;
  createdAt: Date;
  modifiedAt?: Date;
  groupId?: number[];
}
export interface UserGroupResponse {
  groupId: number;
  groupName: string;
  description?: string;
  assignedAt: any;
  groups: UserGroupResponse[];
}

export interface UserGroupAssignment {
  groupId: number;
  groupName: string;
  description?: string;
  assignedAt: Date | string;
}
export interface CreateUserRequest {
  email: string;
}
export interface CreateUserResponse {
  userId: number;
  email: string;
  displayName?: string;
  message: string;
  createdAt: Date;
}
export interface UpdateUserRequest {
  displayName?: string;
  language?: string;
  status?: string;
  lockedUntil?: Date;
  groupId?: number[];
}
export interface UpdateUserResponse {
  userId: number;
  email: string;
  displayName?: string;
  language?: string;
  status: string;
  lockedUntilUtc?: Date;
  modifiedAt?: Date;
  mfaEnabled: boolean;
  groupId: number[];
  message: string;
}
export interface ActivateUserRequest {
  token: string;
  displayName: string;
  password: string;
  confirmPassword: string;
}
export interface ActivateUserResponse {
  userId: number;
  email: string;
  message: string;
  activatedAt: Date;
}
export interface ResendActivationRequest {
  email: string;
}
export interface ResendActivationResponse {
  email: string;
  message: string;
  sentAt: Date;
}
