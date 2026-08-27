from __future__ import annotations

import argparse
import logging

from .agent import DeviceAgent
from .config import DeviceAgentConfig
from .mqtt_client import MqttPublisher
from .sensors.base import VoltageSource
from .sensors.simulator_sensor import SimulatedVoltageSource


def main() -> None:
    parser = argparse.ArgumentParser(prog="device-agent")
    parser.add_argument(
        "--mode",
        choices=["hardware", "simulate"],
        default="simulate",
        help="hardware reads a real ADS1115 over I2C; simulate needs no hardware at all.",
    )
    parser.add_argument("--log-level", default="INFO")
    args = parser.parse_args()

    logging.basicConfig(
        level=args.log_level,
        format="%(asctime)s %(levelname)s %(name)s: %(message)s",
    )

    config = DeviceAgentConfig.from_env()

    voltage_source: VoltageSource
    if args.mode == "hardware":
        from .sensors.ads1115 import Ads1115VoltageSource

        voltage_source = Ads1115VoltageSource()
        source_label = "hardware"
    else:
        voltage_source = SimulatedVoltageSource()
        source_label = "simulator"

    mqtt = MqttPublisher(
        host=config.mqtt_host,
        port=config.mqtt_port,
        client_id=f"device-agent-{config.device_id}",
        username=config.mqtt_username,
        password=config.mqtt_password,
        use_tls=config.mqtt_tls,
    )

    agent = DeviceAgent(config, voltage_source, mqtt, source_label)
    agent.run_forever()


if __name__ == "__main__":
    main()
