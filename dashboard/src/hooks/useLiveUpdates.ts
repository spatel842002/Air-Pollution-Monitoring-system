import { useEffect, useRef, useState } from "react";
import * as signalR from "@microsoft/signalr";
import type { DeviceAlert, TelemetryMessage } from "../api/types";

const HUB_URL: string = import.meta.env.VITE_HUB_URL ?? "/hubs/live-updates";

export type ConnectionState = "connecting" | "connected" | "disconnected";

interface UseLiveUpdatesOptions {
  onTelemetry: (message: TelemetryMessage) => void;
  onAlert: (alert: DeviceAlert) => void;
}

/**
 * Subscribes to processing-api's SignalR hub for one device. Telemetry/alert
 * pushes are handed straight to the caller's callbacks from inside the hub's
 * own event handlers (not synchronized back out via extra effect-driven
 * state), so the caller decides how to fold them into its own state without
 * this hook creating a second render pass for every push. The hub itself is
 * backed by a Redis pub/sub backplane server-side, so this works the same way
 * regardless of how many processing-api instances are running.
 */
export function useLiveUpdates(deviceId: string | null, { onTelemetry, onAlert }: UseLiveUpdatesOptions) {
  const [connectionState, setConnectionState] = useState<ConnectionState>("connecting");
  const connectionRef = useRef<signalR.HubConnection | null>(null);
  const onTelemetryRef = useRef(onTelemetry);
  const onAlertRef = useRef(onAlert);
  useEffect(() => {
    onTelemetryRef.current = onTelemetry;
    onAlertRef.current = onAlert;
  }, [onTelemetry, onAlert]);

  useEffect(() => {
    if (!deviceId) {
      return;
    }

    const connection = new signalR.HubConnectionBuilder()
      .withUrl(HUB_URL)
      .withAutomaticReconnect()
      .build();
    connectionRef.current = connection;

    connection.on("TelemetryReceived", (message: TelemetryMessage) => {
      if (message.device_id === deviceId) {
        onTelemetryRef.current(message);
      }
    });
    connection.on("AlertRaised", (alert: DeviceAlert) => {
      if (alert.device_id === deviceId) {
        onAlertRef.current(alert);
      }
    });
    connection.onreconnecting(() => setConnectionState("connecting"));
    connection.onreconnected(() => setConnectionState("connected"));
    connection.onclose(() => setConnectionState("disconnected"));

    connection
      .start()
      .then(() => {
        setConnectionState("connected");
        return connection.invoke("SubscribeToDevice", deviceId);
      })
      .catch(() => setConnectionState("disconnected"));

    return () => {
      connection.stop().catch(() => {
        // Best-effort cleanup; the connection is being torn down anyway.
      });
    };
  }, [deviceId]);

  return { connectionState };
}
