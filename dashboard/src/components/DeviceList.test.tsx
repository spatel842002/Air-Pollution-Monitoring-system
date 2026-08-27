import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import type { DeviceSummary } from "../api/types";
import { DeviceList } from "./DeviceList";

function makeDevice(deviceId: string): DeviceSummary {
  return {
    deviceId,
    latest: {
      schema_version: "1.0",
      device_id: deviceId,
      timestamp: "2026-01-01T00:00:00.000Z",
      sequence: 1,
      source: "simulator",
      readings: {
        co_ppm: 1.234,
        air_quality_index_raw: 45.6,
        rs_ro_ratio_co: 1.5,
        rs_ro_ratio_air_quality: 1.1,
        temperature_celsius: null,
        humidity_percent: null,
      },
    },
  };
}

describe("DeviceList", () => {
  it("shows an empty state when there are no devices", () => {
    render(<DeviceList devices={[]} selectedDeviceId={null} onSelect={vi.fn()} />);
    expect(screen.getByText(/no devices have reported/i)).toBeInTheDocument();
  });

  it("renders one entry per device with its latest CO reading", () => {
    render(
      <DeviceList
        devices={[makeDevice("sim-001"), makeDevice("sim-002")]}
        selectedDeviceId={null}
        onSelect={vi.fn()}
      />,
    );
    expect(screen.getByText("sim-001")).toBeInTheDocument();
    expect(screen.getByText("sim-002")).toBeInTheDocument();
    expect(screen.getAllByText(/CO 1.2 ppm/)).toHaveLength(2);
  });

  it("marks the selected device as pressed", () => {
    render(
      <DeviceList devices={[makeDevice("sim-001")]} selectedDeviceId="sim-001" onSelect={vi.fn()} />,
    );
    expect(screen.getByRole("button", { name: /sim-001/ })).toHaveAttribute("aria-pressed", "true");
  });

  it("calls onSelect with the clicked device id", async () => {
    const onSelect = vi.fn();
    const user = userEvent.setup();
    render(<DeviceList devices={[makeDevice("sim-001")]} selectedDeviceId={null} onSelect={onSelect} />);

    await user.click(screen.getByRole("button", { name: /sim-001/ }));

    expect(onSelect).toHaveBeenCalledWith("sim-001");
  });
});
