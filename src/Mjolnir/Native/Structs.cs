using System.Runtime.InteropServices;

namespace Mjolnir.Native;

[StructLayout(LayoutKind.Sequential)]
internal struct POINT
{
    public int X;
    public int Y;
}

[StructLayout(LayoutKind.Sequential)]
internal struct MSLLHOOKSTRUCT
{
    public POINT Pt;
    public uint MouseData;
    public uint Flags;
    public uint Time;
    public nint DwExtraInfo;
}

[StructLayout(LayoutKind.Sequential)]
internal struct RECT
{
    public int Left;
    public int Top;
    public int Right;
    public int Bottom;

    public int Width => Right - Left;
    public int Height => Bottom - Top;
}

[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
internal struct MONITORINFO
{
    public int CbSize;
    public RECT RcMonitor;
    public RECT RcWork;
    public uint DwFlags;
}

[StructLayout(LayoutKind.Sequential)]
internal struct PROPERTYKEY
{
    public Guid FmtId;
    public uint Pid;
}

[StructLayout(LayoutKind.Explicit, Size = 24)]
internal struct PROPVARIANT
{
    [FieldOffset(0)]
    public ushort Vt;

    [FieldOffset(8)]
    public nint PointerValue;
}

internal enum MonitorDefaultTo : uint
{
    Null = 0,
    Nearest = 2
}

internal enum ShowWindowCommand : int
{
    Show = 5,
    Restore = 9
}

internal enum SetWindowPosFlags : uint
{
    NoSize = 0x0001,
    NoMove = 0x0002,
    NoZOrder = 0x0004,
    NoActivate = 0x0010,
    ShowWindow = 0x0040
}

internal enum GetWindowType : uint
{
    Owner = 4
}

[Flags]
internal enum FlashWindowFlags : uint
{
    Stop = 0,
    Caption = 1,
    Tray = 2,
    All = 3,
    Timer = 4,
    TimerNoForeground = 12
}

[StructLayout(LayoutKind.Sequential)]
internal struct FlashWindowInfo
{
    public uint CbSize;
    public nint Hwnd;
    public FlashWindowFlags DwFlags;
    public uint UCount;
    public uint DwTimeout;
}

internal enum WindowLongIndex : int
{
    ExStyle = -20
}

[Flags]
internal enum WindowExtendedStyle : int
{
    AppWindow = 0x00040000,
    ToolWindow = 0x00000080
}

internal enum TreeScope : int
{
    Element = 1,
    Children = 2,
    Descendants = 4,
    Parent = 8,
    Subtree = Element | Children | Descendants
}

internal enum ControlType : int
{
    Button = 50000
}
