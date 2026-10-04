#!/usr/bin/env python3
"""Compile parser-only host tests; shutdown system calls are linker mocks."""
import os
from pathlib import Path
import subprocess
import tempfile

root = Path(__file__).resolve().parent
source = (root / "homeharbor-verity.c").read_text()
for prefix in ("X", "BW_ENV", "A" * 64):
    with tempfile.TemporaryDirectory(prefix="arch-ab-parser-test-") as temporary:
        directory = Path(temporary)
        rendered = source
        for key, value in {
            "ENVIRONMENT_PREFIX": prefix,
            "PACKAGE_PREFIX": "test-appliance",
            "KERNEL_PARAMETER_PREFIX": "test-kernel",
            "EFI_VARIABLE_PREFIX": "TestAppliance",
            "EFI_VENDOR_GUID": "12345678-9abc-4def-8123-456789abcdef",
        }.items():
            rendered = rendered.replace("@ARCH_AB_" + key + "@", value)
        assert "@ARCH_AB_" not in rendered
        source_path = directory / "init.c"
        source_path.write_text(rendered)
        executable = directory / "test-env-parser"
        subprocess.run([
            os.environ.get("CC", "cc"), "-std=c11", "-O2", "-Wall", "-Wextra", "-Werror",
            "-ffunction-sections", "-fdata-sections", "-Wl,--gc-sections",
            "-Wl,--wrap=sync", "-Wl,--wrap=reboot", "-Wl,--wrap=pause",
            f'-DARCH_AB_INIT_SOURCE="{source_path}"', f'-DTEST_ENV_PREFIX="{prefix}"',
            str(root / "test_env_parser.c"), "-o", str(executable),
        ], check=True)
        subprocess.run([str(executable)], check=True, timeout=10)
