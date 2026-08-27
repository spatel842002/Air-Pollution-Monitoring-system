import type { TelemetryMessage } from "../api/types";

interface HistoryTableProps {
  readings: TelemetryMessage[];
}

export function HistoryTable({ readings }: HistoryTableProps) {
  if (readings.length === 0) {
    return null;
  }

  return (
    <div className="history-table-wrapper">
      <table className="history-table">
        <caption className="sr-only">Recent readings, newest first</caption>
        <thead>
          <tr>
            <th scope="col">Time</th>
            <th scope="col">Source</th>
            <th scope="col">CO (ppm)</th>
            <th scope="col">Air quality index (raw)</th>
          </tr>
        </thead>
        <tbody>
          {readings.map((reading) => (
            <tr key={`${reading.device_id}-${reading.sequence}`}>
              <td>{new Date(reading.timestamp).toLocaleString()}</td>
              <td>{reading.source}</td>
              <td>{reading.readings.co_ppm.toFixed(2)}</td>
              <td>{reading.readings.air_quality_index_raw.toFixed(1)}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
