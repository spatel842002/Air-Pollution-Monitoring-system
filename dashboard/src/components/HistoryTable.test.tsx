import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import type { TelemetryMessage } from "../api/types";
import { HistoryTable } from "./HistoryTable";

function makeReading(sequence: number): TelemetryMessage {
  return {
    schema_version: "1.0",
    device_id: "sim-001",
    timestamp: "2026-01-01T00:00:00.000Z",
    sequence,
    source: "simulator",
    readings: {
      co_ppm: 1.23,
      air_quality_index_raw: 45.6,
      rs_ro_ratio_co: 1.5,
      rs_ro_ratio_air_quality: 1.1,
      temperature_celsius: null,
      humidity_percent: null,
    },
  };
}

describe("HistoryTable", () => {
  it("renders nothing when there are no readings", () => {
    const { container } = render(<HistoryTable readings={[]} />);
    expect(container).toBeEmptyDOMElement();
  });

  it("renders one row per reading", () => {
    render(<HistoryTable readings={[makeReading(1), makeReading(2)]} />);
    expect(screen.getAllByRole("row")).toHaveLength(3); // header + 2 data rows
  });

  it("formats CO ppm to two decimal places", () => {
    render(<HistoryTable readings={[makeReading(1)]} />);
    expect(screen.getByText("1.23")).toBeInTheDocument();
  });
});
