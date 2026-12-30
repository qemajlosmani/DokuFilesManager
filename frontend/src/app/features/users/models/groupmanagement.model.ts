export interface PermissionGroup {
  userGroupId: number;
  name: string;
  description?: string;
  isActive: boolean;
}

export interface CursorPagedResult<T> {
  data: T[];
  pageSize: number;
  nextCursor?: string;
  previousCursor?: string;
  totalCount: number;
}

export interface CreateGroupRequest {
  name: string;
  description?: string;
}

export interface UpdateGroupRequest {
  name?: string;
  description?: string;
  isActive?: boolean;
}

export interface GroupPermissionsResponse {
  userGroupId: number;
  name: string;
  tasks: PermissionTask[];
}

export interface PermissionTask {
  taskId: number;
  taskName: string;
  displayName: string;
  canCreate: boolean;
  canRead: boolean;
  canUpdate: boolean;
  canDelete: boolean;
  category: string;
}

export enum PermissionAction {
  Create = 0,
  Read   = 1,
  Update = 2,
  Delete = 3
}

export interface SetPermissionItem {
  resourceCode: string;
  action: PermissionAction;
}

export interface SetPermissionsRequest {
  permissions: SetPermissionItem[];
}

// ── Category-level access ─────────────────────────────────────────────────────

export interface CategoryAccessItem {
  categoryId: number;
  name: string;
  parentId?: number;
  hasAccess: boolean;
}

export interface SetCategoryPermissionsRequest {
  accessibleCategoryIds: number[];
}
