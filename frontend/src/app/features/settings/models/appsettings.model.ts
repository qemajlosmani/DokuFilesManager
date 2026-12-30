export interface AppSettingResponse {
  key: string;
  value: string | null;
  description: string | null;
  isEditable: boolean;
  isPublic: boolean;
  /** Passwords arrive as a row of stars; sending the stars back keeps the stored value. */
  isSecret: boolean;
  updatedAt: string;
}

export interface UpdateAppSettingRequest {
  key: string;
  value: string | null;
}


export interface BulkUpdateSettingsResponse {
  message: string;
}

export const SettingKeys = {
  SCANNER_ENABLED:     'scanner.enabled',
  SCANNER_SERVICE_URL: 'scanner.serviceUrl',
  SCANNER_MAIN_API_URL: 'scanner.mainApiUrl',

  STORAGE_ROOT_PATH:      'storage.rootPath',
  STORAGE_MAX_FILE_SIZE:  'storage.maxFileSizeMb',

  OCR_ENABLED:              'ocr.enabled',
  OCR_SERVICE_URL:          'ocr.serviceUrl',
  OCR_SUPPORTED_EXTENSIONS: 'ocr.supportedExtensions',

  EMAIL_SMTP_HOST:     'email.smtpHost',
  EMAIL_SMTP_PORT:     'email.smtpPort',
  EMAIL_FROM_ADDRESS:  'email.fromAddress',
} as const;

export type SettingKey = typeof SettingKeys[keyof typeof SettingKeys];
