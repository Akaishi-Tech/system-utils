# system-utils

Reusable A/B boot, signed OTA, verified-boot, and block-device safety utilities for Arch Linux appliances.

Requires a .NET 10 SDK compatible with [global.json](global.json) (10.0.109, with `latestFeature` roll-forward). Run the C host tests on Linux with GNU Make and a host C compiler (`cc` by default).

```sh
git clone https://github.com/Akaishi-Tech/system-utils.git
cd system-utils
```

## Build and test

```sh
dotnet restore system-utils.slnx
dotnet build system-utils.slnx --no-restore -p:TreatWarningsAsErrors=true
dotnet test tests/HomeHarbor.SystemUtils.Tests/HomeHarbor.SystemUtils.Tests.csproj --no-build
```

Run the C boot selector's `BootCurrent` handoff tests with mocked EFI services:

```sh
make -C boot/bootloader test
```

These commands compile the .NET tooling and run unit and C host tests. Runtime or destructive integration tests must run in disposable VMs, never on the host.

## Included components

- EFI A/B boot-state and one-shot/default slot helpers.
- Signed OTA manifest canonicalization and release anti-rollback sequencing.
- OTA bundle apply/commit orchestration, inactive-slot writes, and atomic ESP selector updates.
- AVB partition naming, super-device mapping, and archive/path safety helpers.
- C boot selector, AVB verifier, and initramfs dm-verity helper under `boot/`.
- mkinitcpio install and runtime hooks under `os/mkinitcpio/`.
- Shared command runner, bounded fetcher, and runtime SELinux synchronization helpers.

## Consumer layout

`system-build` pins this repository as `external/system-utils`. HomeHarbor pins `system-build` recursively, which gives runtime projects and the image builder one exact system-utils revision.

`SystemUtilityAssets` resolves the checkout from `ARCH_AB_SYSTEM_UTILS_ROOT`, from the standard `tools/system-build/external/system-utils` consumer layout, or by walking up from the current binary.

Extracted from HomeHarbor, this repository retains the `HomeHarbor.Tooling` assembly and namespace for consumer compatibility.

See [AGENTS.md](AGENTS.md) for contribution, verification, and writing conventions.

## License

GPL-3.0-only. See `LICENSE`.
