# system-utils

Reusable low-level components for seamless A/B Arch Linux appliances. This repository was extracted from HomeHarbor so other appliance projects can reuse its verified boot state, OTA manifest, release-sequence, block-device safety, SELinux runtime, and boot helper implementations.

The first extracted release intentionally preserves the `HomeHarbor.Tooling` namespace and binary name so existing appliances can migrate without a flag day. Product-neutral APIs and file names can now evolve here without coupling that work to the HomeHarbor control plane.

## Included components

- EFI A/B boot-state and one-shot/default slot helpers.
- Signed OTA manifest canonicalization and release anti-rollback sequencing.
- OTA bundle apply/commit orchestration, inactive-slot writes, and atomic ESP selector updates.
- AVB partition naming, super-device mapping, and archive/path safety helpers.
- C boot selector, AVB verifier, and initramfs dm-verity helper under `boot/`.
- mkinitcpio install and runtime hooks under `os/mkinitcpio/`.
- Shared command runner, bounded fetcher, and runtime SELinux synchronization helpers.

## Build and test

Requires the .NET SDK pinned by `global.json`.

```sh
dotnet restore system-utils.slnx
dotnet build system-utils.slnx --no-restore
dotnet test tests/HomeHarbor.SystemUtils.Tests/HomeHarbor.SystemUtils.Tests.csproj --no-build
```

The C boot selector host tests can be run with:

```sh
make -C boot/bootloader test
```

`SystemUtilityAssets` resolves the checkout from `ARCH_AB_SYSTEM_UTILS_ROOT`, from the standard `tools/system-build/external/system-utils` consumer layout, or by walking up from the current binary.

## Consumer layout

`system-build` pins this repository as `external/system-utils`. HomeHarbor pins `system-build` recursively, which gives runtime projects and the image builder one exact system-utils revision.

## License

GPL-3.0-only. See `LICENSE`.
