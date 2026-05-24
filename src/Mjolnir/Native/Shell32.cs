using System.Runtime.InteropServices;

namespace Mjolnir.Native;

[ComImport]
[Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IPropertyStore
{
    int GetCount(out uint cProps);
    int GetAt(uint iProp, out PROPERTYKEY pkey);
    int GetValue(ref PROPERTYKEY key, out PROPVARIANT pv);
    int SetValue(ref PROPERTYKEY key, ref PROPVARIANT propvar);
    int Commit();
}

internal static class Shell32
{
    internal static readonly PROPERTYKEY PkeyAppUserModelId = new()
    {
        FmtId = new Guid("9F4C2855-9F79-4F39-8EF2-8B6F8254485E"),
        Pid = 5
    };

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    internal static extern int SHGetPropertyStoreForWindow(nint hwnd, ref Guid riid, out IPropertyStore propertyStore);
}

internal static class Ole32
{
    internal const ushort VtLpWSTR = 31;

    [DllImport("ole32.dll")]
    internal static extern int PropVariantClear(ref PROPVARIANT pvar);
}
