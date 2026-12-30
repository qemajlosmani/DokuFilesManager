export interface ScannerDevice {
  deviceId: string;
  name: string;
  description: string;
}

export interface ScanRequest {
  deviceId?: string;
  dpi: number;
  colorMode: 'Color' | 'Grayscale' | 'BlackAndWhite';
  outputFormat: 'PDF' | 'PNG';
  scanSource: 'Flatbed' | 'Feeder';
  bearerToken: string;
  categoryId?: number;
  fileName?: string;
}

export interface ScanOnlyRequest {
  deviceId?: string;
  dpi: number;
  colorMode: 'Color' | 'Grayscale' | 'BlackAndWhite';
  outputFormat: 'PDF' | 'PNG';
  scanSource: 'Flatbed' | 'Feeder';
}

export interface ScanOnlyResult {
  success: boolean;
  tempFileId?: string;
  fileName?: string;
  previewBase64?: string;
  errorDetail?: string;
  pageCount?: number;
}

export interface ConfirmScanRequest {
  tempFileId: string;
  outputFormat: 'PDF' | 'PNG';
  bearerToken: string;
  categoryId?: number;
  fileName?: string;
}

export interface ScanResult {
  success: boolean;
  message: string;
  fileName?: string;
  uploadedFileId?: string;
  errorDetail?: string;
}

export interface AgentStatus {
  running: boolean;
  version: string;
  machineName: string;
  timestamp: string;
}
