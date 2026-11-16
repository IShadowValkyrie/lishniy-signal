#define _POSIX_C_SOURCE 200809L
#include <errno.h>
#include <limits.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <unistd.h>

/* Native entry point, not a renderer or a graphics API fallback. Unity must
 * receive the SDL window backend before its graphics initialization starts.
 * XWayland avoids the native Wayland FIFO protocol failure on tested NVIDIA.
 * The payload and all of its shaders use Vulkan on both window systems. */
int main(int argc, char **argv)
{
    char executable[PATH_MAX];
    ssize_t length = readlink("/proc/self/exe", executable, sizeof executable - 1);
    if (length < 0 || (size_t)length >= sizeof executable - 1) {
        perror("Cannot locate game launcher");
        return 1;
    }
    executable[length] = '\0';
    char *slash = strrchr(executable, '/');
    if (!slash) return 1;
    *slash = '\0';
    if (chdir(executable) != 0) { perror("Cannot open game directory"); return 1; }

    const char *display = getenv("DISPLAY");
    if (display && *display && setenv("SDL_VIDEODRIVER", "x11", 1) != 0) {
        perror("Cannot select X11 window backend");
        return 1;
    }
    /* Preserve all caller arguments, exit code, process identity and signals. */
    (void)argc;
    argv[0] = "./Player/LishniySignal.x86_64";
    execv(argv[0], argv);
    fprintf(stderr, "Cannot start Unity player: %s\n", strerror(errno));
    return 1;
}
