export interface CategoryListItem {
  categoryId: number;
  name: string;
  folderPath: string;
  parentId: number | null;
  isActive: boolean;
  depth: number;
  fullLabel: string;
}

export interface CategoryNode {
  categoryId: number;
  name: string;
  folderPath: string;
  description?: string;
  parentId: number | null;
  isActive: boolean;
  sortOrder: number;
  createdAt: string;
  modifiedAt?: string;
  children: CategoryNode[];
}
