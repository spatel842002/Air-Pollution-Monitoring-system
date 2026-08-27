using ProcessingApi.Contracts;
using ProcessingApi.Options;

namespace ProcessingApi.Domain;

/// <summary>
/// Pure threshold evaluation: given a reading and the configured thresholds,
/// decide which alerts (if any) should fire. See docs/runbook.md for the
/// rationale behind the default threshold values and docs/calibration.md for
/// why air_quality_index_raw is an uncalibrated proxy, not certified CO2 ppm.
/// </summary>
public sealed class AlertEvaluator
{
    private readonly ProcessingOptions _options;

    public AlertEvaluator(ProcessingOptions options)
    {
        _options = options;
    }

    public IReadOnlyList<RaisedAlert> Evaluate(TelemetryMessage message)
    {
        var alerts = new List<RaisedAlert>();

        EvaluateMetric(
            alerts,
            message,
            metric: "co_ppm",
            value: message.Readings.CoPpm,
            warningThreshold: _options.AlertCoPpmWarning,
            criticalThreshold: _options.AlertCoPpmCritical,
            warningRule: "co_ppm_warning",
            criticalRule: "co_ppm_critical");

        EvaluateMetric(
            alerts,
            message,
            metric: "air_quality_index_raw",
            value: message.Readings.AirQualityIndexRaw,
            warningThreshold: _options.AlertAirQualityWarning,
            criticalThreshold: _options.AlertAirQualityCritical,
            warningRule: "air_quality_warning",
            criticalRule: "air_quality_critical");

        return alerts;
    }

    private static void EvaluateMetric(
        List<RaisedAlert> alerts,
        TelemetryMessage message,
        string metric,
        double value,
        double warningThreshold,
        double criticalThreshold,
        string warningRule,
        string criticalRule)
    {
        if (value >= criticalThreshold)
        {
            alerts.Add(new RaisedAlert(metric, criticalRule, "critical", value, criticalThreshold));
        }
        else if (value >= warningThreshold)
        {
            alerts.Add(new RaisedAlert(metric, warningRule, "warning", value, warningThreshold));
        }
    }
}

public sealed record RaisedAlert(
    string Metric,
    string Rule,
    string Severity,
    double Value,
    double Threshold);
