import type { DeviceSummary } from "../api/types";

interface DeviceListProps {
  devices: DeviceSummary[];
  selectedDeviceId: string | null;
  onSelect: (deviceId: string) => void;
}

export function DeviceList({ devices, selectedDeviceId, onSelect }: DeviceListProps) {
  if (devices.length === 0) {
    return <p className="empty-state">No devices have reported telemetry yet.</p>;
  }

  return (
    <ul className="device-list" aria-label="Devices">
      {devices.map((device) => {
        const isSelected = device.deviceId === selectedDeviceId;
        return (
          <li key={device.deviceId}>
            <button
              type="button"
              className={isSelected ? "device-item device-item--selected" : "device-item"}
              aria-pressed={isSelected}
              onClick={() => onSelect(device.deviceId)}
            >
              <span className="device-id">{device.deviceId}</span>
              {device.latest ? (
                <span className="device-summary">
                  CO {device.latest.readings.co_ppm.toFixed(1)} ppm · AQ{" "}
                  {device.latest.readings.air_quality_index_raw.toFixed(0)}
                </span>
              ) : (
                <span className="device-summary">No readings yet</span>
              )}
            </button>
          </li>
        );
      })}
    </ul>
  );
}
