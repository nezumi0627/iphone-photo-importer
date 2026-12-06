// Read-only WPD probe based on Microsoft's Windows Portable Devices COM interfaces.
// Lists the device's published Internal Storage/DCIM folder names; does not modify or copy media.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;

[StructLayout(LayoutKind.Sequential)] struct Key { public Guid fmtid; public uint pid; }

[ComImport, Guid("a1567595-4c2f-4574-a6fa-ecef917b9a40"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IManager {
    void GetDevices([Out, MarshalAs(UnmanagedType.LPArray, ArraySubType=UnmanagedType.LPWStr, SizeParamIndex=1)] string[] ids, ref uint count);
    void RefreshDeviceList();
    void GetDeviceFriendlyName(string id, IntPtr name, ref uint chars);
}
[ComImport, Guid("625e2df8-6392-4cf0-9ad1-3cfa5f17775c"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IDevice {
    void Open([MarshalAs(UnmanagedType.LPWStr)] string id, IValues clientInfo);
    void SendCommand(uint flags, IValues parameters, out IValues results);
    void Content(out IContent content);
    void Capabilities(out IntPtr capabilities);
    void Cancel(); void Close();
}
[ComImport, Guid("6a96ed84-7c73-4480-9938-bf5af477d426"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IContent {
    void EnumObjects(uint flags, [MarshalAs(UnmanagedType.LPWStr)] string parent, IValues filter, out IEnumIds result);
    void Properties(out IProperties properties);
}
[ComImport, Guid("10ece955-cf41-4728-bfa0-41eedf1bbf19"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IEnumIds {
    [PreserveSig] int Next(uint count, [Out, MarshalAs(UnmanagedType.LPArray, ArraySubType=UnmanagedType.LPWStr, SizeParamIndex=0)] string[] ids, out uint fetched);
    void Skip(uint count); void Reset(); void Clone(out IEnumIds clone); void Cancel();
}
[ComImport, Guid("7f6d695c-03df-4439-a809-59266beee3a6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IProperties {
    void GetSupportedProperties(string id, out IKeys keys);
    void GetPropertyAttributes(string id, ref Key key, out IntPtr values);
    void GetValues([MarshalAs(UnmanagedType.LPWStr)] string id, IKeys keys, out IValues values);
}
[ComImport, Guid("dada2357-e0ad-492e-98db-dd61c53ba353"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IKeys { void GetCount(out uint count); void GetAt(uint index, ref Key key); }
[ComImport, Guid("6848f6f2-3155-4f86-b6f5-263eeeab3143"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IValues {
    void GetCount(out uint count); void GetAt(uint index, IntPtr key, IntPtr value);
    void SetValue(ref Key key, IntPtr value); void GetValue(ref Key key, IntPtr value);
    void SetStringValue(ref Key key, string value);
    void GetStringValue(ref Key key, [MarshalAs(UnmanagedType.LPWStr)] out string value);
}
class WpdProbe {
    const string DEVICE = "DEVICE";
    static readonly Key NameKey = new Key { fmtid = new Guid("EF6B490D-5CD8-437A-AFFC-DA8B60EE4A3C"), pid = 4 };
    static string Name(IProperties p, string id) { try { IKeys keys; p.GetSupportedProperties(id, out keys); uint count; keys.GetCount(out count); var available=new List<Key>(); for(uint i=0;i<count;i++){var k=new Key(); keys.GetAt(i,ref k); available.Add(k);} IValues v; p.GetValues(id, keys, out v); foreach(var key in available) if(key.fmtid==NameKey.fmtid && (key.pid==4 || key.pid==12)) { string n; var copy=key; try { v.GetStringValue(ref copy,out n); if(!String.IsNullOrEmpty(n)) return n; } catch {} } throw new Exception("No supported string name property; keys="+String.Join(",",available.ConvertAll(k=>k.pid.ToString()))); } catch(Exception ex) { throw new Exception("Name lookup failed for object ID " + id + ", HRESULT=0x" + ex.HResult.ToString("X8")+", "+ex.Message, ex); } }
    static List<string> Children(IContent c, string parent) {
        IEnumIds e; c.EnumObjects(0, parent, null, out e); var result = new List<string>();
        while (true) { string[] ids = new string[32]; uint got; int hr = e.Next(32, ids, out got); for (int i=0;i<got;i++) result.Add(ids[i]); if (hr != 0 || got == 0) break; }
        return result;
    }
    static void Main() {
        var mgr=(IManager)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("0af10cec-2ecd-4b92-9581-34f6ae0637f3")));
        mgr.RefreshDeviceList(); uint count=0; mgr.GetDevices(null, ref count); if(count==0){Console.WriteLine("WPD reports no devices."); return;}
        string[] ids=new string[count]; mgr.GetDevices(ids, ref count);
        foreach(string id in ids) {
            if(id==null || id.IndexOf("vid_05ac",StringComparison.OrdinalIgnoreCase)<0) continue;
            Console.WriteLine("Apple device: " + id);
            try {
            var dev=(IDevice)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("728a21c5-3d9e-48d7-9810-864848f0f404")));
            Console.WriteLine("Opening WPD session...");
            var client=(IValues)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("0c15d503-d017-47ce-9016-7b3f978721cc")));
            dev.Open(id, client); Console.WriteLine("Opened."); IContent c; dev.Content(out c); IProperties p; c.Properties(out p);
            foreach(var root in Children(c, DEVICE)) {
                string rn=Name(p,root); Console.WriteLine("ROOT " + rn);
                if(!rn.Equals("Internal Storage",StringComparison.OrdinalIgnoreCase)) continue;
                foreach(var item in Children(c,root)) {
                    string n=Name(p,item); Console.WriteLine("  " + n);
                    if(n.Equals("DCIM",StringComparison.OrdinalIgnoreCase)) foreach(var folder in Children(c,item)) Console.WriteLine("    " + Name(p,folder));
                    else if(n.StartsWith("20",StringComparison.Ordinal)) { var watch=Stopwatch.StartNew(); int children=Children(c,item).Count; Console.WriteLine("    WPD child count="+children+" elapsed_ms="+watch.ElapsedMilliseconds); }
                }
            }
            dev.Close();
            } catch(Exception ex) { Console.WriteLine("WPD failure at current step: " + ex.GetType().FullName + " HRESULT=0x" + ex.HResult.ToString("X8") + " Message=" + ex.Message); }
        }
    }
}
