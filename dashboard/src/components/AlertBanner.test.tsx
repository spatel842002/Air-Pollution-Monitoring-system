import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import type { DeviceAlert } from "../api/types";
import { AlertBanner } from "./AlertBanner";

function makeAlert(overrides: Partial<DeviceAlert> = {}): DeviceAlert {
  return {
    schema_version: "1.0",
    alert_id: "alert-1",
    device_id: "sim-001",
    raised_at: "2026-01-01T00:00:00.000Z",
    severity: "warning",
    rule: "co_ppm_warning",
    metric: "co_ppm",
    value: 10,
    threshold: 9,
    resolved_at: null,
    ...overrides,
  };
}

describe("AlertBanner", () => {
  it("renders nothing when there are no alerts", () => {
    const { container } = render(<AlertBanner alerts={[]} />);
    expect(container).toBeEmptyDOMElement();
  });

  it("renders a warning banner for a single warning alert", () => {
    render(<AlertBanner alerts={[makeAlert()]} />);
    const banner = screen.getByRole("alert");
    expect(banner).toHaveClass("alert-banner--warning");
    expect(screen.getByText("1 active alert")).toBeInTheDocument();
  });

  it("escalates the banner to critical if any alert is critical", () => {
    render(<AlertBanner alerts={[makeAlert(), makeAlert({ alert_id: "alert-2", severity: "critical" })]} />);
    const banner = screen.getByRole("alert");
    expect(banner).toHaveClass("alert-banner--critical");
    expect(screen.getByText("2 active alerts")).toBeInTheDocument();
  });
});
