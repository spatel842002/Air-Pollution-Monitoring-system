namespace ProcessingApi.Api;

public static class DeviceEndpoints
{
    public static RouteGroupBuilder MapDeviceEndpoints(this RouteGroupBuilder group)
    {
        group.MapGet("/devices", DeviceHandlers.ListDevices)
            .WithName("ListDevices")
            .WithSummary("List every device that has ever reported telemetry, with its latest reading.");

        group.MapGet("/devices/{deviceId}/latest", DeviceHandlers.GetLatestReading)
            .WithName("GetLatestReading")
            .WithSummary("The most recent telemetry reading for one device.");

        group.MapGet("/devices/{deviceId}/history", DeviceHandlers.GetDeviceHistory)
            .WithName("GetDeviceHistory")
            .WithSummary("Recent telemetry readings for one device, newest first.");

        group.MapGet("/devices/{deviceId}/alerts", DeviceHandlers.GetDeviceAlerts)
            .WithName("GetDeviceAlerts")
            .WithSummary("Recent alerts for one device, newest first.");

        group.MapGet("/alerts", DeviceHandlers.ListRecentAlerts)
            .WithName("ListRecentAlerts")
            .WithSummary("Recent alerts across every device, newest first.");

        return group;
    }
}
