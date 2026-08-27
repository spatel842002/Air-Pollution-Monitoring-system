import type { DeviceAlert } from "../api/types";

interface AlertBannerProps {
  alerts: DeviceAlert[];
}

export function AlertBanner({ alerts }: AlertBannerProps) {
  if (alerts.length === 0) {
    return null;
  }

  const worst = alerts.some((alert) => alert.severity === "critical") ? "critical" : "warning";

  return (
    <div
      role="alert"
      className={worst === "critical" ? "alert-banner alert-banner--critical" : "alert-banner alert-banner--warning"}
    >
      <strong>{alerts.length === 1 ? "1 active alert" : `${alerts.length} active alerts`}</strong>
      <ul>
        {alerts.map((alert) => (
          <li key={alert.alert_id}>
            [{alert.severity}] {alert.metric} = {alert.value.toFixed(1)} (threshold {alert.threshold})
          </li>
        ))}
      </ul>
    </div>
  );
}
