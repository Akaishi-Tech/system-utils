#ifndef ARCH_AB_PRODUCT_H
#define ARCH_AB_PRODUCT_H

#ifndef ARCH_AB_PRODUCT_NAME
#define ARCH_AB_PRODUCT_NAME L"HomeHarbor"
#endif

#ifndef ARCH_AB_BOOT_STATE_PATH
#define ARCH_AB_BOOT_STATE_PATH L"\\EFI\\HomeHarbor\\boot_state.json"
#endif

#ifndef ARCH_AB_CACHE_PATH
#define ARCH_AB_CACHE_PATH L"\\EFI\\HomeHarbor\\current.efi"
#endif

#ifndef ARCH_AB_BOOT_NEXT_NAME
#define ARCH_AB_BOOT_NEXT_NAME L"HomeHarborBootNext"
#endif

#ifndef ARCH_AB_BOOT_CURRENT_NAME
#define ARCH_AB_BOOT_CURRENT_NAME L"HomeHarborBootCurrent"
#endif

#ifndef ARCH_AB_DATA_PASSPHRASE_NAME
#define ARCH_AB_DATA_PASSPHRASE_NAME L"HomeHarborDataPassphrase"
#endif

#ifndef ARCH_AB_DATA_UNLOCK_MODE_NAME
#define ARCH_AB_DATA_UNLOCK_MODE_NAME L"HomeHarborDataUnlockMode"
#endif

#ifndef ARCH_AB_VBMETA_WARNING_DISABLED_NAME
#define ARCH_AB_VBMETA_WARNING_DISABLED_NAME L"HomeHarborVbmetaPreflightWarningDisabled"
#endif

#ifndef ARCH_AB_SECURE_BOOT_WARNING_DISABLED_NAME
#define ARCH_AB_SECURE_BOOT_WARNING_DISABLED_NAME L"HomeHarborSecureBootWarningDisabled"
#endif

#ifndef ARCH_AB_EFI_VENDOR_GUID
#define ARCH_AB_EFI_VENDOR_GUID {0x8BE4DF61, 0x93CA, 0x4D2C, {0xBB, 0x7C, 0x0F, 0x9D, 0x9A, 0xEE, 0x5F, 0x3A}}
#endif

#ifndef ARCH_AB_WARN_SECURE_BOOT
#define ARCH_AB_WARN_SECURE_BOOT 1
#endif

#ifndef ARCH_AB_AVB_FAIL_CLOSED
#define ARCH_AB_AVB_FAIL_CLOSED 0
#endif

#endif
