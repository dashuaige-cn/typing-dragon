using System;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace TypingDragon
{
    internal static class RawInput
    {
        internal const int Message = 0x00ff;
        private const uint InputSink = 0x00000100;
        private const uint ReadInput = 0x10000003;
        private const uint Mouse = 0;
        private const uint Keyboard = 1;
        private const ushort KeyBreak = 0x0001;
        private const ushort ExtendedKey = 0x0006;
        private const ushort ButtonDown = 0x0155;
        private const ushort Wheel = 0x0c00;
        private const uint KeyboardSize = 16;
        private const uint MouseSize = 24;

        private static readonly uint HeaderSize = (uint)Marshal.SizeOf(typeof(Header));
        private static readonly uint PacketSize = (uint)Marshal.SizeOf(typeof(Packet));

        [StructLayout(LayoutKind.Sequential)]
        private struct Device
        {
            public ushort UsagePage;
            public ushort Usage;
            public uint Flags;
            public IntPtr Window;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Header
        {
            public uint Type;
            public uint Size;
            public IntPtr Device;
            public IntPtr WParam;
        }

        [StructLayout(LayoutKind.Explicit, Size = (int)MouseSize)]
        private struct Payload
        {
            [FieldOffset(0)] public ushort ScanCode;
            [FieldOffset(2)] public ushort KeyFlags;
            [FieldOffset(4)] public ushort MouseFlags;
            [FieldOffset(6)] public ushort VirtualKey;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Packet
        {
            public Header Header;
            public Payload Data;
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterRawInputDevices(Device[] devices, uint count, uint size);

        [DllImport("user32.dll")]
        private static extern uint GetRawInputData(IntPtr rawInput, uint command, out Packet data,
            ref uint size, uint headerSize);

        internal static void Register(IntPtr window)
        {
            Device[] devices =
            {
                new Device { UsagePage = 1, Usage = 6, Flags = InputSink, Window = window },
                new Device { UsagePage = 1, Usage = 2, Flags = InputSink, Window = window }
            };
            if (!RegisterRawInputDevices(devices, (uint)devices.Length, (uint)Marshal.SizeOf(typeof(Device))))
                throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        internal static void Read(IntPtr handle, Action<bool> onKey, Action onMouse, Action onScroll)
        {
            uint size = PacketSize;
            Packet packet;
            uint copied = GetRawInputData(handle, ReadInput, out packet, ref size, HeaderSize);
            if (copied <= PacketSize)
                Dispatch(packet, copied, onKey, onMouse, onScroll);
        }

        private static void Dispatch(Packet packet, uint size, Action<bool> onKey, Action onMouse, Action onScroll)
        {
            if (packet.Header.Type == Keyboard && size >= HeaderSize + KeyboardSize)
            {
                ushort scan = packet.Data.ScanCode;
                ushort key = packet.Data.VirtualKey;
                ushort flags = packet.Data.KeyFlags;
                if ((flags & KeyBreak) == 0 && scan > 0 && scan != 0xff && key < 0xff && !IsModifier(key))
                    onKey((flags & ExtendedKey) != 0 || IsRightSide(scan));
            }
            else if (packet.Header.Type == Mouse && size >= HeaderSize + MouseSize)
            {
                ushort flags = packet.Data.MouseFlags;
                if ((flags & ButtonDown) != 0)
                    onMouse();
                if ((flags & Wheel) != 0)
                    onScroll();
            }
        }

        private static bool IsModifier(ushort key)
        {
            return (key >= 0x10 && key <= 0x12) || (key >= 0x5b && key <= 0x5c)
                || (key >= 0xa0 && key <= 0xa5);
        }

        private static bool IsRightSide(ushort scan)
        {
            // Physical rows of the main keyboard and the number pad.
            return (scan >= 0x07 && scan <= 0x0e) || (scan >= 0x15 && scan <= 0x1c)
                || (scan >= 0x23 && scan <= 0x28) || (scan >= 0x31 && scan <= 0x35)
                || (scan >= 0x47 && scan <= 0x53);
        }

        internal static void SelfTest()
        {
            int left = 0, right = 0, clicks = 0, scrolls = 0;
            Action<bool> key = hand => { if (hand) right++; else left++; };
            Action click = () => clicks++;
            Action scroll = () => scrolls++;
            Packet sample = new Packet();
            sample.Header.Type = Keyboard;
            sample.Data.ScanCode = 0x1e;
            sample.Data.VirtualKey = 0x41;
            uint keySize = HeaderSize + KeyboardSize;
            Dispatch(sample, keySize, key, click, scroll);
            sample.Data.ScanCode = 0x24;
            sample.Data.VirtualKey = 0x4a;
            Dispatch(sample, keySize, key, click, scroll);
            sample.Data.KeyFlags = KeyBreak;
            Dispatch(sample, keySize, key, click, scroll);
            sample.Data.KeyFlags = 0;
            sample.Data.VirtualKey = 0x10;
            Dispatch(sample, keySize, key, click, scroll);
            sample.Header.Type = Mouse;
            sample.Data.MouseFlags = 0x0401;
            Dispatch(sample, HeaderSize + MouseSize - 1, key, click, scroll);
            Dispatch(sample, HeaderSize + MouseSize, key, click, scroll);
            if (left != 1 || right != 1 || clicks != 1 || scrolls != 1)
                throw new InvalidOperationException("Raw Input event dispatch failed.");
        }
    }
}
