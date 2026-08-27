# Licenses and attribution

This project's own code is MIT-licensed -- see [LICENSE](../LICENSE) at the
repo root.

For the full list of third-party packages, container images, and their
licenses, see [THIRD_PARTY_NOTICES.md](../THIRD_PARTY_NOTICES.md) at the
repo root (kept there rather than under `docs/` so it's visible alongside
`LICENSE` at a glance).

Notable items worth calling out directly:

- **Sensor calibration curves** (`device_agent/mq_calc.py`): derived from
  the MQ-7/MQ-135 manufacturer datasheets' published sensitivity graphs --
  public technical documentation, not a licensed or proprietary dataset. See
  [docs/calibration.md](calibration.md).
- **Test library choice**: the .NET test suite uses Shouldly (BSD-3-Clause)
  rather than FluentAssertions specifically to avoid FluentAssertions v8+'s
  Xceed Community License (non-commercial-use restriction) leaking an extra
  license condition into an MIT-licensed repository. See
  [THIRD_PARTY_NOTICES.md](../THIRD_PARTY_NOTICES.md) for detail.
- **AGPL-3.0 development dependencies** (MinIO, Grafana): used unmodified as
  local infrastructure via Docker Compose, never redistributed as part of
  this project's own code or images. Their AGPL obligations attach to
  MinIO/Grafana's own source, not to this repository.
- **Screenshot**: `docs/assets/dashboard-live-alert.png` is an original
  capture of this project's own running dashboard, not third-party media.
