ROOT := $(abspath ../..)
OUTPUT ?= $(ROOT)/artifacts/arch-ab-boot.efi
BUILD_DIR ?= $(ROOT)/.work/efi-loader

CLANG ?= clang
HOST_CC ?= cc

SOURCES := \
	HomeHarborBoot.c \
	avb.c \
	boot_image.c \
	boot_state.c \
	console.c \
	erofs_reader.c \
	esp_cache.c \
	globals.c \
	partitions.c \
	pe.c \
	util.c \
	variables.c

HEADERS := $(wildcard *.h)
OBJECTS := $(SOURCES:%.c=$(BUILD_DIR)/%.obj)
AVB_PUBLIC_KEY_HEADER ?= $(BUILD_DIR)/homeharbor-avb-public-key.h
PRODUCT_HEADER ?= $(BUILD_DIR)/arch-ab-product.h

CFLAGS := \
	--target=x86_64-unknown-windows \
	-ffreestanding \
	-fshort-wchar \
	-fno-builtin \
	-fno-stack-protector \
	-mno-red-zone \
	-nostdlib \
	-I$(CURDIR)

LDFLAGS := \
	--target=x86_64-unknown-windows \
	-fuse-ld=lld-link \
	-nostdlib \
	-Wl,/entry:efi_main \
	-Wl,/subsystem:efi_application \
	-Wl,/nodefaultlib

.PHONY: all clean test

all: $(OUTPUT)

test: $(BUILD_DIR)/test_boot_current
	$(BUILD_DIR)/test_boot_current

$(BUILD_DIR)/test_boot_current: test_boot_current.c variables.c variables.h globals.c globals.h efi.h product.h test_product.h
	@mkdir -p "$(BUILD_DIR)"
	$(HOST_CC) -std=c11 -O2 -Wall -Wextra -fshort-wchar -ffunction-sections -fdata-sections -Wl,--gc-sections -I"$(CURDIR)" -include test_product.h \
		test_boot_current.c variables.c globals.c -o "$@"

$(OUTPUT): $(OBJECTS)
	@mkdir -p "$(dir $@)"
	$(CLANG) $(LDFLAGS) -o "$@" $(OBJECTS)
	@echo "Built $@"

$(BUILD_DIR)/%.obj: %.c $(HEADERS) $(PRODUCT_HEADER)
	@mkdir -p "$(BUILD_DIR)"
	$(CLANG) $(CFLAGS) -include "$(PRODUCT_HEADER)" -c "$<" -o "$@"

$(BUILD_DIR)/avb.obj: avb.c $(HEADERS) $(AVB_PUBLIC_KEY_HEADER) $(PRODUCT_HEADER)
	@mkdir -p "$(BUILD_DIR)"
	$(CLANG) $(CFLAGS) -include "$(PRODUCT_HEADER)" -include "$(AVB_PUBLIC_KEY_HEADER)" -c "$<" -o "$@"

$(AVB_PUBLIC_KEY_HEADER):
	@echo "AVB public key header is missing: $@" >&2
	@echo "Generate it with the system-build tool before invoking make." >&2
	@exit 1

$(PRODUCT_HEADER):
	@echo "Arch A/B product header is missing: $@" >&2
	@echo "Generate it with the system-build tool before invoking make." >&2
	@exit 1

clean:
	rm -rf "$(BUILD_DIR)"
