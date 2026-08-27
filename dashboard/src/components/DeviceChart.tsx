import { CartesianGrid, Legend, Line, LineChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from "recharts";
import type { TelemetryMessage } from "../api/types";

interface DeviceChartProps {
  readings: TelemetryMessage[];
}

export function DeviceChart({ readings }: DeviceChartProps) {
  if (readings.length === 0) {
    return <p className="empty-state">No history yet for this device.</p>;
  }

  // History comes back newest-first from the API; charts read left-to-right
  // as time moving forward.
  const chartData = [...readings]
    .reverse()
    .map((reading) => ({
      time: new Date(reading.timestamp).toLocaleTimeString(),
      "CO (ppm)": reading.readings.co_ppm,
      "Air quality index (raw)": reading.readings.air_quality_index_raw,
    }));

  return (
    <div className="device-chart" role="img" aria-label="Recent CO and air quality readings over time">
      <ResponsiveContainer width="100%" height={280}>
        <LineChart data={chartData}>
          <CartesianGrid strokeDasharray="3 3" />
          <XAxis dataKey="time" minTickGap={24} />
          <YAxis />
          <Tooltip />
          <Legend />
          <Line type="monotone" dataKey="CO (ppm)" stroke="#e2622b" dot={false} isAnimationActive={false} />
          <Line
            type="monotone"
            dataKey="Air quality index (raw)"
            stroke="#2b6be2"
            dot={false}
            isAnimationActive={false}
          />
        </LineChart>
      </ResponsiveContainer>
    </div>
  );
}
