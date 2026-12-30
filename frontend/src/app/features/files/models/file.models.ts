export type FileFilterPreset = 'None' | 'Starred' | 'Spreadsheets' | 'Images' | 'Scanned' | 'Scanner';

export class FileListItemResponse {
  fileId!: number;
  originalFileName!: string;
  storedFileName!: string;
  relativePath!: string;
  mimeType!: string;
  extension!: string;
  fileSizeBytes!: number;
  categoryId!: number;
  categoryName?: string;
  description?: string;
  starred!: boolean;
  fromScanner!: boolean;
  extractionStatus!: string;
  extractionErrorMessage?: string;
  extractionAttemptCount!: number;
  extractionAttemptedAt?: Date;
  tags: string[] = [];
  createdAt!: Date;
  modifiedAt?: Date;
}

export class FileResponse {
  fileId!: number;
  originalFileName!: string;
  storedFileName!: string;
  relativePath!: string;
  mimeType!: string;
  extension!: string;
  fileSizeBytes!: number;
  categoryId!: number;
  categoryName?: string;
  description?: string;
  starred!: boolean;
  fromScanner!: boolean;
  extractionStatus!: string;
  extractionErrorMessage?: string;
  extractionAttemptCount!: number;
  extractionAttemptedAt?: Date;
  tags: string[] = [];
  createdAt!: Date;
  modifiedAt?: Date;
}

export class FileFilterRequest {
  search?: string;
  extension?: string;
  tags?: string[];
  sortBy?: string;
  dateFilter?: string;
  pageSize?: number;
  cursor?: string;
  direction?: 'Next' | 'Previous';
  preset?: FileFilterPreset;
}

export class FileSearchRequest extends FileFilterRequest {
  categoryId?: number;
}

export class CursorPagedResult<T> {
  data: T[] = [];
  pageSize!: number;
  nextCursor?: string;
  previousCursor?: string;
  totalCount!: number;
}
