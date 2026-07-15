# Repository Guidelines

This repository owns reusable Arch appliance A/B, OTA, verified-boot, block-device safety, and runtime system utilities extracted from HomeHarbor.

- Prefer C# for JSON canonicalization, signature checks, release sequencing, slot decisions, path safety, and process orchestration.
- Keep shell and mkinitcpio files as thin integration glue with `set -euo pipefail` where supported.
- Preserve compatibility for the `HomeHarbor.Tooling` assembly and namespace until consumers have an explicit versioned migration.
- Add MSTest unit coverage for behavior changes. Runtime or destructive integration tests must run in disposable VMs, never on the host.
- Never weaken fail-closed OTA, AVB, path, or block-device checks to make a test pass.
