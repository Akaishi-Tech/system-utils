ROOT := $(abspath ../..)
OUTPUT ?= $(ROOT)/artifacts/arch-ab-verity
BUILD_DIR ?= $(ROOT)/.work/init-helper

CC ?= cc
CFLAGS ?= -O2 -Wall -Wextra

ifeq ($(ARCH_AB_DEBUG_INITRAMFS_SHELL),1)
ifneq ($(or $(ARCH_AB_CHANNEL),dev),dev)
$(error ARCH_AB_DEBUG_INITRAMFS_SHELL=1 is only allowed with ARCH_AB_CHANNEL=dev)
endif
CFLAGS += -DARCH_AB_ENABLE_INITRAMFS_EMERGENCY_SHELL=1
endif

PRODUCT_SOURCE ?=
SOURCES := $(PRODUCT_SOURCE)

.PHONY: all clean

all: $(OUTPUT)

$(OUTPUT): $(SOURCES)
	@mkdir -p "$(dir $@)" "$(BUILD_DIR)"
	@test -n "$(PRODUCT_SOURCE)" || { echo "PRODUCT_SOURCE must name a rendered consumer boot source" >&2; exit 1; }
	$(CC) $(CFLAGS) -o "$@" $(SOURCES)
	@echo "Built $@"

clean:
	rm -rf "$(BUILD_DIR)"
	rm -f "$(OUTPUT)"

.PHONY: test
test:
	CC="$(CC)" python3 test_env_parser.py
