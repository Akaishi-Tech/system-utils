ROOT := $(abspath ../..)
OUTPUT ?= $(ROOT)/artifacts/arch-ab-avb
BUILD_DIR ?= $(ROOT)/.work/avb-helper

CC ?= cc
CFLAGS ?= -O2 -Wall -Wextra
LDLIBS ?= -lcrypto

PRODUCT_SOURCE ?=
SOURCES := $(PRODUCT_SOURCE)

.PHONY: all clean

all: $(OUTPUT)

$(OUTPUT): $(SOURCES)
	@mkdir -p "$(dir $@)" "$(BUILD_DIR)"
	@test -n "$(PRODUCT_SOURCE)" || { echo "PRODUCT_SOURCE must name a rendered consumer boot source" >&2; exit 1; }
	$(CC) $(CFLAGS) -o "$@" $(SOURCES) $(LDLIBS)
	@echo "Built $@"

clean:
	rm -rf "$(BUILD_DIR)"
	rm -f "$(OUTPUT)"
