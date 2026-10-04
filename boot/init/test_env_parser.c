#define _GNU_SOURCE
#include <assert.h>
#include <setjmp.h>

#define main arch_ab_init_main
#include ARCH_AB_INIT_SOURCE
#undef main

static jmp_buf failure_target;
static int expect_failure;
static int shutdown_calls;

void __wrap_sync(void) {
    shutdown_calls++;
}

int __wrap_reboot(int command) {
    (void)command;
    if (!expect_failure) {
        fputs("unexpected fail-closed parser rejection\n", stderr);
        exit(1);
    }
    longjmp(failure_target, 1);
}

int __wrap_pause(void) {
    abort();
}

int main(void) {
    const char *digest = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";
    const char *uuid = "12345678-1234-1234-1234-123456789abc";
    read_boot_env_line(TEST_ENV_PREFIX "_ADDON_GPU_DRIVER_SHA256", digest);
    assert(strcmp(get_addon_sha("gpu-driver"), digest) == 0);
    read_data_env_line(TEST_ENV_PREFIX "_DATA_DEVICE_COUNT", "2");
    read_data_env_line(TEST_ENV_PREFIX "_DATA_LUKS_UUID_0", uuid);
    read_data_env_line(TEST_ENV_PREFIX "_DATA_MAPPER_0", "test-data-0");
    read_data_env_line(TEST_ENV_PREFIX "_DATA_LUKS_UUID_1", uuid);
    read_data_env_line(TEST_ENV_PREFIX "_DATA_MAPPER_1", "test-data-1");
    assert(state.data_device_count == 2);
    assert(state.data_device_capacity >= 2);
    assert(strcmp(state.data_devices[0].luks_uuid, uuid) == 0);
    assert(strcmp(state.data_devices[0].mapper, "test-data-0") == 0);
    assert(strcmp(state.data_devices[1].mapper, "test-data-1") == 0);
    assert(shutdown_calls == 0);

    /* Invalid inputs must still reach the mocked fail-closed shutdown path. */
    expect_failure = 1;
    if (setjmp(failure_target) == 0) {
        read_data_env_line(TEST_ENV_PREFIX "_DATA_LUKS_UUID_bad", uuid);
        assert(!"invalid index was accepted");
    }
    assert(shutdown_calls == 1);
    if (setjmp(failure_target) == 0) {
        read_boot_env_line(TEST_ENV_PREFIX "_ADDON_GPU_DRIVER_SHA256", "bad-digest");
        assert(!"invalid addon digest was accepted");
    }
    assert(shutdown_calls == 2);
    puts("init environment parser tests passed");
    return 0;
}
