/* Explicit fixture profile for host tests with mocked EFI services. */
#define ARCH_AB_PRODUCT_NAME L"TestAppliance"
#define ARCH_AB_BOOT_STATE_PATH L"\\EFI\\TestAppliance\\boot_state.json"
#define ARCH_AB_CACHE_PATH L"\\EFI\\TestAppliance\\current.efi"
#define ARCH_AB_BOOT_NEXT_NAME L"TestApplianceBootNext"
#define ARCH_AB_BOOT_CURRENT_NAME L"TestApplianceBootCurrent"
#define ARCH_AB_DATA_PASSPHRASE_NAME L"TestApplianceDataPassphrase"
#define ARCH_AB_DATA_UNLOCK_MODE_NAME L"TestApplianceDataUnlockMode"
#define ARCH_AB_VBMETA_WARNING_DISABLED_NAME L"TestApplianceVbmetaPreflightWarningDisabled"
#define ARCH_AB_SECURE_BOOT_WARNING_DISABLED_NAME L"TestApplianceSecureBootWarningDisabled"
#define ARCH_AB_EFI_VENDOR_GUID {0x12345678, 0x9ABC, 0x4DEF, {0x81, 0x23, 0x45, 0x67, 0x89, 0xAB, 0xCD, 0xEF}}
#define ARCH_AB_WARN_SECURE_BOOT 1
#define ARCH_AB_AVB_FAIL_CLOSED 1
