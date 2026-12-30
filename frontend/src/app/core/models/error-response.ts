export interface ErrorResponse {
  title?: string;
  message?: string;
  errorCode?: number;
}
export interface ApiError extends Error {
  status?: number;
  title?: string;
  errorCode?: number;
  userMessage: string;
  /** Same text as userMessage, in the shape of an API error body. */
  error?: ErrorResponse;
  raw?: unknown;
}
