#include <stdint.h>

// Deliberately doesn't include interop.h: C has no other way to control the
// bits above a returned bool.
uint32_t dirty_false_bits(void) { return 0xABCDEF00u; }
uint32_t dirty_false(void) { return 0xABCDEF00u; }
