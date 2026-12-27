#include <pthread.h>
#include <stdint.h>
#include <string.h>
#include <sys/mman.h>
#include <libkern/OSCacheControl.h>

int random_seeds_patch(void *src, const void *stub, unsigned long len) {
    pthread_jit_write_protect_np(0);
    memcpy(src, stub, len);
    pthread_jit_write_protect_np(1);
    sys_icache_invalidate(src, len);
    return 0;
}

void *random_seeds_alloc_exec(unsigned long len) {
    void *p = mmap(NULL, len, PROT_READ | PROT_WRITE | PROT_EXEC, MAP_PRIVATE | MAP_ANON | MAP_JIT, -1, 0);
    if (p == MAP_FAILED) {
        return NULL;
    }
    return p;
}
