// Mirrors contracts/schemas/telemetry.schema.json and alert.schema.json --
// the API returns exactly these shapes (System.Text.Json's default
// camelCase-preserving-snake_case behavior means processing-api serializes
// the C# records using the same snake_case property names as the schema).

export interface TelemetryReadings {
  co_ppm: number;
  air_quality_index_raw: number;
  rs_ro_ratio_co: number;
  rs_ro_ratio_air_quality: number;
  temperature_celsius: number | null;
  humidity_percent: number | null;
}

export interface TelemetryMessage {
  schema_version: string;
  device_id: string;
  timestamp: string;
  sequence: number;
  source: "hardware" | "simulator";
  readings: TelemetryReadings;
}

export type AlertSeverity = "warning" | "critical";

export interface DeviceAlert {
  schema_version: string;
  alert_id: string;
  device_id: string;
  raised_at: string;
  severity: AlertSeverity;
  rule: string;
  metric: "co_ppm" | "air_quality_index_raw";
  value: number;
  threshold: number;
  resolved_at: string | null;
}

export interface DeviceSummary {
  deviceId: string;
  latest: TelemetryMessage | null;
}
