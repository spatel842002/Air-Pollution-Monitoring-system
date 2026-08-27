using ProcessingApi.Domain;
using Shouldly;
using Xunit;

namespace ProcessingApi.Tests.Domain;

public class AlertEvaluatorTests
{
    [Fact]
    public void Clean_air_reading_raises_no_alerts()
    {
        var evaluator = new AlertEvaluator(TestFixtures.Options());
        var message = TestFixtures.Telemetry(coPpm: 1.0, airQualityIndexRaw: 20.0);

        var alerts = evaluator.Evaluate(message);

        alerts.ShouldBeEmpty();
    }

    [Fact]
    public void Co_ppm_at_warning_threshold_raises_a_warning_alert()
    {
        var evaluator = new AlertEvaluator(TestFixtures.Options());
        var message = TestFixtures.Telemetry(coPpm: 9.0);

        var alerts = evaluator.Evaluate(message);

        alerts.Count.ShouldBe(1);
        alerts[0].Metric.ShouldBe("co_ppm");
        alerts[0].Severity.ShouldBe("warning");
    }

    [Fact]
    public void Co_ppm_at_critical_threshold_raises_a_critical_alert_not_a_warning()
    {
        var evaluator = new AlertEvaluator(TestFixtures.Options());
        var message = TestFixtures.Telemetry(coPpm: 35.0);

        var alerts = evaluator.Evaluate(message);

        alerts.Count.ShouldBe(1);
        alerts[0].Severity.ShouldBe("critical");
        alerts[0].Rule.ShouldBe("co_ppm_critical");
    }

    [Fact]
    public void Air_quality_and_co_can_both_alert_independently()
    {
        var evaluator = new AlertEvaluator(TestFixtures.Options());
        var message = TestFixtures.Telemetry(coPpm: 40.0, airQualityIndexRaw: 250.0);

        var alerts = evaluator.Evaluate(message);

        alerts.Count.ShouldBe(2);
        alerts.ShouldContain(a => a.Metric == "co_ppm" && a.Severity == "critical");
        alerts.ShouldContain(a => a.Metric == "air_quality_index_raw" && a.Severity == "warning");
    }

    [Fact]
    public void Reading_just_below_warning_threshold_raises_nothing()
    {
        var evaluator = new AlertEvaluator(TestFixtures.Options());
        var message = TestFixtures.Telemetry(coPpm: 8.99);

        var alerts = evaluator.Evaluate(message);

        alerts.ShouldBeEmpty();
    }
}
