import { afterEach, describe, expect, it, vi } from "vitest";
import { apiClient, ApiError } from "./client";

describe("apiClient", () => {
  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it("fetches and returns devices on success", async () => {
    const devices = [{ deviceId: "sim-001", latest: null }];
    vi.stubGlobal(
      "fetch",
      vi.fn().mockResolvedValue(new Response(JSON.stringify(devices), { status: 200 })),
    );

    const result = await apiClient.listDevices();

    expect(result).toEqual(devices);
    expect(fetch).toHaveBeenCalledWith("/api/devices");
  });

  it("throws ApiError with the status code on a non-2xx response", async () => {
    vi.stubGlobal("fetch", vi.fn().mockResolvedValue(new Response("not found", { status: 404 })));

    try {
      await apiClient.getLatestReading("missing-device");
      expect.unreachable("expected getLatestReading to throw");
    } catch (error) {
      expect(error).toBeInstanceOf(ApiError);
      expect((error as ApiError).status).toBe(404);
    }
  });

  it("URL-encodes the device id in path segments", async () => {
    vi.stubGlobal(
      "fetch",
      vi.fn().mockResolvedValue(new Response(JSON.stringify([]), { status: 200 })),
    );

    await apiClient.getDeviceHistory("device with spaces", 25);

    expect(fetch).toHaveBeenCalledWith("/api/devices/device%20with%20spaces/history?limit=25");
  });
});
