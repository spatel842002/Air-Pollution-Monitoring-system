import type { DeviceAlert, DeviceSummary, TelemetryMessage } from "./types";

// VITE_API_BASE_URL lets the dashboard point at any processing-api instance
// (local docker-compose, a remote deployment) without a rebuild -- see
// docs/environment-variables.md. Defaults to same-origin /api for the case
// where a reverse proxy serves both the built dashboard and the API.
const API_BASE_URL: string = import.meta.env.VITE_API_BASE_URL ?? "/api";

export class ApiError extends Error {
  constructor(
    public readonly status: number,
    message: string,
  ) {
    super(message);
    this.name = "ApiError";
  }
}

async function getJson<T>(path: string): Promise<T> {
  const response = await fetch(`${API_BASE_URL}${path}`);
  if (!response.ok) {
    throw new ApiError(response.status, `${path} returned HTTP ${response.status}`);
  }
  return (await response.json()) as T;
}

export const apiClient = {
  listDevices: (): Promise<DeviceSummary[]> => getJson<DeviceSummary[]>("/devices"),

  getLatestReading: (deviceId: string): Promise<TelemetryMessage> =>
    getJson<TelemetryMessage>(`/devices/${encodeURIComponent(deviceId)}/latest`),

  getDeviceHistory: (deviceId: string, limit = 100): Promise<TelemetryMessage[]> =>
    getJson<TelemetryMessage[]>(`/devices/${encodeURIComponent(deviceId)}/history?limit=${limit}`),

  getDeviceAlerts: (deviceId: string, limit = 50): Promise<DeviceAlert[]> =>
    getJson<DeviceAlert[]>(`/devices/${encodeURIComponent(deviceId)}/alerts?limit=${limit}`),

  listRecentAlerts: (limit = 50): Promise<DeviceAlert[]> =>
    getJson<DeviceAlert[]>(`/alerts?limit=${limit}`),
};
