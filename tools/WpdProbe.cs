// Read-only WPD probe based on Microsoft's Windows Portable Devices COM interfaces.
// Lists the device's published Internal Storage/DCIM folder names; does not modify or copy media.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;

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
    void Transfer(out IResources resources);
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
    void SetUnsignedIntegerValue(ref Key key, uint value); void GetUnsignedIntegerValue(ref Key key, out uint value);
    void SetSignedIntegerValue(ref Key key, int value); void GetSignedIntegerValue(ref Key key, out int value);
    void SetUnsignedLargeIntegerValue(ref Key key, ulong value); void GetUnsignedLargeIntegerValue(ref Key key, out ulong value);
    void SetSignedLargeIntegerValue(ref Key key, long value); void GetSignedLargeIntegerValue(ref Key key, out long value);
    void SetFloatValue(ref Key key, float value); void GetFloatValue(ref Key key, out float value);
    void SetErrorValue(ref Key key, int value); void GetErrorValue(ref Key key, out int value);
    void SetKeyValue(ref Key key, ref Key value); void GetKeyValue(ref Key key, out Key value);
    void SetBoolValue(ref Key key, int value); void GetBoolValue(ref Key key, out int value);
    void SetIUnknownValue(ref Key key, IntPtr value); void GetIUnknownValue(ref Key key, out IntPtr value);
    void SetGuidValue(ref Key key, ref Guid value); void GetGuidValue(ref Key key, out Guid value);
}
[ComImport, Guid("fd8878ac-d841-4d17-891c-e6829cdb6934"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IResources {
    void GetSupportedResources(string id, out IKeys keys);
    void GetResourceAttributes(string id, ref Key key, out IValues values);
    void GetStream([MarshalAs(UnmanagedType.LPWStr)] string id, ref Key key, uint mode, ref uint optimalBufferSize, out IStream stream);
}
class WpdProbe {
    const string DEVICE = "DEVICE";
    static readonly Guid ObjectFmt = new Guid("EF6B490D-5CD8-437A-AFFC-DA8B60EE4A3C");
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
            List<string> sampleIds=null; string persistedObjectId=null;
            foreach(var root in Children(c, DEVICE)) {
                string rn=Name(p,root); Console.WriteLine("ROOT " + rn);
                if(!rn.Equals("Internal Storage",StringComparison.OrdinalIgnoreCase)) continue;
                foreach(var item in Children(c,root)) {
                    string n=Name(p,item); Console.WriteLine("  " + n);
                    if(n.Equals("DCIM",StringComparison.OrdinalIgnoreCase)) foreach(var folder in Children(c,item)) Console.WriteLine("    " + Name(p,folder));
                    else if(n.Equals("202611_a",StringComparison.Ordinal)) { sampleIds=Children(c,item); Console.WriteLine("    WPD child count="+sampleIds.Count); try { IValues fv; p.GetValues(item,null,out fv); var fk=new Key{fmtid=ObjectFmt,pid=7}; Guid fg; fv.GetGuidValue(ref fk,out fg); Console.WriteLine("    Folder content type="+fg); } catch(Exception ex) { Console.WriteLine("    Folder type unavailable: 0x"+ex.HResult.ToString("X8")); } }
                }
            }
            if(sampleIds!=null && sampleIds.Count>0) {
                string testId=sampleIds[0]; persistedObjectId=testId; var watch=Stopwatch.StartNew(); IValues values; p.GetValues(testId,null,out values); Console.WriteLine("GetValues(all) ms="+watch.ElapsedMilliseconds);
                foreach(uint pid in new uint[]{4,11,12,19,20}) { var key=new Key{fmtid=ObjectFmt,pid=pid}; try { string s; values.GetStringValue(ref key,out s); Console.WriteLine("string pid="+pid+" value="+s); } catch { try { ulong n; values.GetUnsignedLargeIntegerValue(ref key,out n); Console.WriteLine("uint64 pid="+pid+" value="+n); } catch { Console.WriteLine("pid="+pid+" unavailable as string/u64"); } } }
                IResources resources; c.Transfer(out resources); IKeys rkeys; resources.GetSupportedResources(testId,out rkeys); uint rcount; rkeys.GetCount(out rcount); Console.WriteLine("Supported resources="+rcount); for(uint ri=0;ri<rcount;ri++){var rk=new Key();rkeys.GetAt(ri,ref rk);Console.WriteLine("  resource="+rk.fmtid+"/"+rk.pid);} var thumb=new Key{fmtid=new Guid("C7C407BA-98FA-46B5-9960-23FEC124CFDE"),pid=0}; uint buffer=0;
                try { IStream stream; resources.GetStream(testId,ref thumb,0,ref buffer,out stream); byte[] data=new byte[64]; IntPtr read=Marshal.AllocHGlobal(4); try { stream.Read(data,64,read); Console.WriteLine("Thumbnail stream read bytes="+Marshal.ReadInt32(read)+" signature="+BitConverter.ToString(data,0,4)+" optimal buffer="+buffer); } finally { Marshal.FreeHGlobal(read); Marshal.ReleaseComObject(stream); } } catch(Exception ex) { Console.WriteLine("Thumbnail resource unavailable: 0x"+ex.HResult.ToString("X8")); }
                var original=new Key{fmtid=new Guid("E81E79BE-34F0-41BF-B53F-F1A06AE87842"),pid=0}; buffer=0;
                try { IStream stream; resources.GetStream(testId,ref original,0,ref buffer,out stream); byte[] data=new byte[64]; IntPtr read=Marshal.AllocHGlobal(4); try { stream.Read(data,64,read); Console.WriteLine("Original stream read bytes="+Marshal.ReadInt32(read)+" signature="+BitConverter.ToString(data,0,4)+" optimal buffer="+buffer); } finally { Marshal.FreeHGlobal(read); Marshal.ReleaseComObject(stream); } } catch(Exception ex) { Console.WriteLine("Original resource unavailable: 0x"+ex.HResult.ToString("X8")); }
                int tested=Math.Min(128,sampleIds.Count), names=0, sizes=0; long totalBytes=0; watch.Restart();
                for(int i=0;i<tested;i++) { IValues row; try { p.GetValues(sampleIds[i],null,out row); string n=null; foreach(uint pid in new uint[]{4,12}) { try { var k=new Key{fmtid=ObjectFmt,pid=pid}; row.GetStringValue(ref k,out n); if(!String.IsNullOrEmpty(n))break; } catch {} } if(!String.IsNullOrEmpty(n))names++; try { var sk=new Key{fmtid=ObjectFmt,pid=11}; ulong z; row.GetUnsignedLargeIntegerValue(ref sk,out z); totalBytes+=(long)z; sizes++; } catch {} } catch {} }
                Console.WriteLine("WPD metadata batch sample="+tested+" names="+names+" sizes="+sizes+" bytes="+totalBytes+" elapsed_ms="+watch.ElapsedMilliseconds);
            }
            dev.Close();
            if(persistedObjectId!=null) { var dev2=(IDevice)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("728a21c5-3d9e-48d7-9810-864848f0f404"))); var client2=(IValues)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("0c15d503-d017-47ce-9016-7b3f978721cc"))); dev2.Open(id,client2); IContent c2; dev2.Content(out c2); IProperties p2; c2.Properties(out p2); try { IValues v2; p2.GetValues(persistedObjectId,null,out v2); Console.WriteLine("Object ID valid in new WPD session: yes"); } catch { Console.WriteLine("Object ID valid in new WPD session: no"); } dev2.Close(); }
            } catch(Exception ex) { Console.WriteLine("WPD failure at current step: " + ex.GetType().FullName + " HRESULT=0x" + ex.HResult.ToString("X8") + " Message=" + ex.Message); }
        }
    }
}
