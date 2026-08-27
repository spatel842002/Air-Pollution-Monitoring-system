import { useCallback, useEffect, useState } from "react";
import { apiClient } from "../api/client";
import type { DeviceAlert, DeviceSummary, TelemetryMessage } from "../api/types";
import { AlertBanner } from "../components/AlertBanner";
import { DeviceChart } from "../components/DeviceChart";
import { DeviceList } from "../components/DeviceList";
import { HistoryTable } from "../components/HistoryTable";
import { useLiveUpdates } from "../hooks/useLiveUpdates";

const DEVICE_LIST_POLL_MS = 10_000;
const DEVICE_DETAIL_POLL_MS = 5_000;

export function Dashboard() {
  const [devices, setDevices] = useState<DeviceSummary[]>([]);
  const [selectedDeviceId, setSelectedDeviceId] = useState<string | null>(null);
  const [history, setHistory] = useState<TelemetryMessage[]>([]);
  const [alerts, setAlerts] = useState<DeviceAlert[]>([]);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  const handleTelemetry = useCallback((message: TelemetryMessage) => {
    setHistory((current) => [message, ...current].slice(0, 50));
  }, []);
  const handleAlert = useCallback((alert: DeviceAlert) => {
    setAlerts((current) => [alert, ...current].slice(0, 20));
  }, []);

  const { connectionState } = useLiveUpdates(selectedDeviceId, {
    onTelemetry: handleTelemetry,
    onAlert: handleAlert,
  });

  useEffect(() => {
    let cancelled = false;

    async function loadDevices() {
      try {
        const result = await apiClient.listDevices();
        if (cancelled) return;
        setDevices(result);
        setErrorMessage(null);
        setSelectedDeviceId((current) => current ?? result[0]?.deviceId ?? null);
      } catch {
        if (!cancelled) setErrorMessage("Could not reach the API. Is docker compose running?");
      }
    }

    loadDevices();
    const interval = setInterval(loadDevices, DEVICE_LIST_POLL_MS);
    return () => {
      cancelled = true;
      clearInterval(interval);
    };
  }, []);

  useEffect(() => {
    if (!selectedDeviceId) {
      return;
    }

    let cancelled = false;

    async function loadDetail(deviceId: string) {
      try {
        const [recentHistory, recentAlerts] = await Promise.all([
          apiClient.getDeviceHistory(deviceId, 50),
          apiClient.getDeviceAlerts(deviceId, 20),
        ]);
        if (!cancelled) {
          setHistory(recentHistory);
          setAlerts(recentAlerts);
        }
      } catch {
        // The list-level poll above already surfaces a connectivity error.
      }
    }

    loadDetail(selectedDeviceId);
    const interval = setInterval(() => loadDetail(selectedDeviceId), DEVICE_DETAIL_POLL_MS);
    return () => {
      cancelled = true;
      clearInterval(interval);
    };
  }, [selectedDeviceId]);

  return (
    <main className="dashboard">
      <header className="dashboard-header">
        <h1>Air Pollution Monitoring System</h1>
        <span className={`connection-badge connection-badge--${connectionState}`}>{connectionState}</span>
      </header>

      {errorMessage && (
        <p role="alert" className="error-banner">
          {errorMessage}
        </p>
      )}

      <div className="dashboard-layout">
        <section aria-label="Device list">
          <DeviceList devices={devices} selectedDeviceId={selectedDeviceId} onSelect={setSelectedDeviceId} />
        </section>

        <section aria-label="Device detail">
          {selectedDeviceId ? (
            <>
              <h2>{selectedDeviceId}</h2>
              <AlertBanner alerts={alerts} />
              <DeviceChart readings={history} />
              <HistoryTable readings={history} />
            </>
          ) : (
            <p className="empty-state">Select a device to see its readings.</p>
          )}
        </section>
      </div>
    </main>
  );
}
