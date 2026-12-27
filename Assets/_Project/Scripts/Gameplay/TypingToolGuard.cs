#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Runtime.InteropServices;
using AOT;
#endif

namespace ProjectZ.Gameplay
{
    /// <summary>
    /// Keeps typing tools such as UniKey away from the game's keys on Windows. In Vietnamese mode they
    /// catch W, A, S and D to turn them into letters like ư and đ, and a key release can get lost.
    /// Windows asks the newest keyboard hook first, so this one lets letters and digits through to the
    /// game and does not pass them on to older hooks. It stores nothing. Does nothing on other systems.
    /// </summary>
    internal static class TypingToolGuard
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        private const int LowLevelKeyboard = 13;

        // Kept here, or it would be collected while Windows still calls it.
        private static readonly HookProcedure Procedure = OnKey;

        private static IntPtr hook;

        private delegate IntPtr HookProcedure(int code, IntPtr message, IntPtr data);

        /// <summary>
        /// Call again from time to time: a tool that was started later would be asked first, and Windows
        /// drops a hook without notice when the game stalls.
        /// </summary>
        public static void Enable()
        {
            Disable();
            hook = SetWindowsHookEx(LowLevelKeyboard, Procedure, GetModuleHandle(null), 0);
        }

        public static void Disable()
        {
            if (hook == IntPtr.Zero) return;
            UnhookWindowsHookEx(hook);
            hook = IntPtr.Zero;
        }

        [MonoPInvokeCallback(typeof(HookProcedure))]
        private static IntPtr OnKey(int code, IntPtr message, IntPtr data)
        {
            if (code >= 0)
            {
                // The first field is the virtual key. Letters and digits have their ASCII code.
                int key = Marshal.ReadInt32(data);
                bool isTyping = (key >= 'A' && key <= 'Z') || (key >= '0' && key <= '9');
                // Zero lets the key through to the game. Not calling the next hook skips the typing tool.
                if (isTyping) return IntPtr.Zero;
            }

            return CallNextHookEx(IntPtr.Zero, code, message, data);
        }

        [DllImport("user32.dll", EntryPoint = "SetWindowsHookExW", SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int type, HookProcedure procedure, IntPtr module, uint thread);

        [DllImport("user32.dll")]
        private static extern bool UnhookWindowsHookEx(IntPtr hook);

        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr message, IntPtr data);

        [DllImport("kernel32.dll", EntryPoint = "GetModuleHandleW", CharSet = CharSet.Unicode)]
        private static extern IntPtr GetModuleHandle(string name);
#else
        public static void Enable()
        {
        }

        public static void Disable()
        {
        }
#endif
    }
}
