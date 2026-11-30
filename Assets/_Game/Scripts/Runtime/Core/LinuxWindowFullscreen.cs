#if UNITY_STANDALONE_LINUX && !UNITY_EDITOR
using System;
using System.Runtime.InteropServices;

namespace Signal.Core
{
    // XCB keeps X11 errors on this connection separate from Unity's SDL connection.
    internal sealed class LinuxWindowFullscreen : IDisposable
    {
        private const string Xcb = "libxcb.so.1";
        private readonly IntPtr connection;
        private readonly uint root, clients, owner, state, fullscreen;
        private readonly int processId;
        private uint window;

        private LinuxWindowFullscreen(IntPtr connection, int screenIndex)
        {
            this.connection = connection;
            var screen = xcb_setup_roots_iterator(xcb_get_setup(connection));
            for (int i = 0; i < screenIndex && screen.Remaining > 0; i++) xcb_screen_next(ref screen);
            root = screen.Remaining > 0 ? (uint)Marshal.ReadInt32(screen.Data) : 0;
            clients = Atom("_NET_CLIENT_LIST");
            owner = Atom("_NET_WM_PID");
            state = Atom("_NET_WM_STATE");
            fullscreen = Atom("_NET_WM_STATE_FULLSCREEN");
            processId = getpid();
        }

        public static LinuxWindowFullscreen Open()
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DISPLAY"))) return null;
            IntPtr connection = IntPtr.Zero;
            try
            {
                connection = xcb_connect(IntPtr.Zero, out int screen);
                if (connection != IntPtr.Zero && xcb_connection_has_error(connection) == 0)
                {
                    var backend = new LinuxWindowFullscreen(connection, screen);
                    if (backend.root != 0 && Array.IndexOf(backend.Property(backend.root, backend.Atom("_NET_SUPPORTED")), backend.fullscreen) >= 0)
                        return backend;
                }
            }
            catch (DllNotFoundException) { }
            if (connection != IntPtr.Zero) xcb_disconnect(connection);
            return null;
        }

        public bool TryRead(out bool active)
        {
            active = false;
            if (window == 0)
            {
                foreach (uint candidate in Property(root, clients))
                {
                    var pid = Property(candidate, owner);
                    if (pid.Length != 1 || pid[0] != (uint)processId) continue;
                    window = candidate;
                    break;
                }
                if (window == 0) return false;
            }
            active = Array.IndexOf(Property(window, state), fullscreen) >= 0;
            return true;
        }

        public void Set(bool active)
        {
            var message = new ClientMessage
            {
                ResponseType = 33, Format = 32, Window = window, Type = state,
                Action = active ? 1u : 0u, State = fullscreen, Source = 1
            };
            const uint substructureMask = (1u << 19) | (1u << 20);
            xcb_send_event(connection, 0, root, substructureMask, ref message);
            xcb_flush(connection);
        }

        public void Dispose() => xcb_disconnect(connection);

        private uint Atom(string name)
        {
            var cookie = xcb_intern_atom(connection, 1, (ushort)name.Length, name);
            IntPtr reply = xcb_intern_atom_reply(connection, cookie, IntPtr.Zero);
            if (reply == IntPtr.Zero) return 0;
            try { return (uint)Marshal.ReadInt32(reply, 8); }
            finally { free(reply); }
        }

        private uint[] Property(uint target, uint atom)
        {
            if (atom == 0) return Array.Empty<uint>();
            var cookie = xcb_get_property(connection, 0, target, atom, 0, 0, 4096);
            IntPtr reply = xcb_get_property_reply(connection, cookie, IntPtr.Zero);
            if (reply == IntPtr.Zero) return Array.Empty<uint>();
            try
            {
                if (Marshal.ReadByte(reply, 1) != 32) return Array.Empty<uint>();
                int length = xcb_get_property_value_length(reply) / sizeof(uint);
                if (length == 0) return Array.Empty<uint>();
                var values = new uint[length];
                IntPtr data = xcb_get_property_value(reply);
                for (int i = 0; i < length; i++) values[i] = (uint)Marshal.ReadInt32(data, i * sizeof(uint));
                return values;
            }
            finally { free(reply); }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct ScreenIterator { public IntPtr Data; public int Remaining, Index; }

        [StructLayout(LayoutKind.Explicit, Size = 32)]
        private struct ClientMessage
        {
            [FieldOffset(0)] public byte ResponseType;
            [FieldOffset(1)] public byte Format;
            [FieldOffset(4)] public uint Window;
            [FieldOffset(8)] public uint Type;
            [FieldOffset(12)] public uint Action;
            [FieldOffset(16)] public uint State;
            [FieldOffset(24)] public uint Source;
        }

        [DllImport(Xcb)] private static extern IntPtr xcb_connect(IntPtr display, out int screen);
        [DllImport(Xcb)] private static extern int xcb_connection_has_error(IntPtr connection);
        [DllImport(Xcb)] private static extern void xcb_disconnect(IntPtr connection);
        [DllImport(Xcb)] private static extern IntPtr xcb_get_setup(IntPtr connection);
        [DllImport(Xcb)] private static extern ScreenIterator xcb_setup_roots_iterator(IntPtr setup);
        [DllImport(Xcb)] private static extern void xcb_screen_next(ref ScreenIterator screen);
        [DllImport(Xcb)] private static extern uint xcb_intern_atom(IntPtr connection, byte onlyIfExists, ushort length, [MarshalAs(UnmanagedType.LPStr)] string name);
        [DllImport(Xcb)] private static extern IntPtr xcb_intern_atom_reply(IntPtr connection, uint cookie, IntPtr error);
        [DllImport(Xcb)] private static extern uint xcb_get_property(IntPtr connection, byte delete, uint window, uint property, uint type, uint offset, uint length);
        [DllImport(Xcb)] private static extern IntPtr xcb_get_property_reply(IntPtr connection, uint cookie, IntPtr error);
        [DllImport(Xcb)] private static extern int xcb_get_property_value_length(IntPtr reply);
        [DllImport(Xcb)] private static extern IntPtr xcb_get_property_value(IntPtr reply);
        [DllImport(Xcb)] private static extern uint xcb_send_event(IntPtr connection, byte propagate, uint destination, uint eventMask, ref ClientMessage message);
        [DllImport(Xcb)] private static extern int xcb_flush(IntPtr connection);
        [DllImport("libc.so.6")] private static extern int getpid();
        [DllImport("libc.so.6")] private static extern void free(IntPtr pointer);
    }
}
#endif
