using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;

namespace ImportarIPhone
{
    [StructLayout(LayoutKind.Sequential)]
    struct WpdKey { public Guid Format; public uint Id; }

    [ComImport, Guid("a1567595-4c2f-4574-a6fa-ecef917b9a40"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IWpdManager
    {
        void GetDevices([Out, MarshalAs(UnmanagedType.LPArray, ArraySubType = UnmanagedType.LPWStr, SizeParamIndex = 1)] string[] ids, ref uint count);
        void RefreshDeviceList();
    }

    [ComImport, Guid("625e2df8-6392-4cf0-9ad1-3cfa5f17775c"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IWpdDevice
    {
        void Open([MarshalAs(UnmanagedType.LPWStr)] string id, IWpdValues clientInfo);
        void SendCommand(uint flags, IWpdValues parameters, out IWpdValues results);
        void Content(out IWpdContent content);
        void Capabilities(out IntPtr capabilities);
        void Cancel(); void Close();
    }

    [ComImport, Guid("6a96ed84-7c73-4480-9938-bf5af477d426"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IWpdContent
    {
        void EnumObjects(uint flags, [MarshalAs(UnmanagedType.LPWStr)] string parent, IWpdValues filter, out IWpdEnumIds result);
        void Properties(out IWpdProperties properties);
        void Transfer(out IWpdResources resources);
    }

    [ComImport, Guid("10ece955-cf41-4728-bfa0-41eedf1bbf19"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IWpdEnumIds
    {
        [PreserveSig] int Next(uint count, [Out, MarshalAs(UnmanagedType.LPArray, ArraySubType = UnmanagedType.LPWStr, SizeParamIndex = 0)] string[] ids, out uint fetched);
        void Skip(uint count); void Reset(); void Clone(out IWpdEnumIds clone); void Cancel();
    }

    [ComImport, Guid("7f6d695c-03df-4439-a809-59266beee3a6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IWpdProperties
    {
        void GetSupportedProperties(string id, out IntPtr keys);
        void GetPropertyAttributes(string id, ref WpdKey key, out IntPtr values);
        void GetValues([MarshalAs(UnmanagedType.LPWStr)] string id, IWpdKeys keys, out IWpdValues values);
    }

    [ComImport, Guid("dada2357-e0ad-492e-98db-dd61c53ba353"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IWpdKeys
    {
        void GetCount(out uint count); void GetAt(uint index, ref WpdKey key);
    }

    [ComImport, Guid("6848f6f2-3155-4f86-b6f5-263eeeab3143"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IWpdValues
    {
        void GetCount(out uint count); void GetAt(uint index, IntPtr key, IntPtr value);
        void SetValue(ref WpdKey key, IntPtr value); void GetValue(ref WpdKey key, IntPtr value);
        void SetStringValue(ref WpdKey key, string value); [PreserveSig] int GetStringValue(ref WpdKey key, [MarshalAs(UnmanagedType.LPWStr)] out string value);
        void SetUnsignedIntegerValue(ref WpdKey key, uint value); void GetUnsignedIntegerValue(ref WpdKey key, out uint value);
        void SetSignedIntegerValue(ref WpdKey key, int value); void GetSignedIntegerValue(ref WpdKey key, out int value);
        void SetUnsignedLargeIntegerValue(ref WpdKey key, ulong value); [PreserveSig] int GetUnsignedLargeIntegerValue(ref WpdKey key, out ulong value);
        void SetSignedLargeIntegerValue(ref WpdKey key, long value); void GetSignedLargeIntegerValue(ref WpdKey key, out long value);
        void SetFloatValue(ref WpdKey key, float value); void GetFloatValue(ref WpdKey key, out float value);
        void SetErrorValue(ref WpdKey key, int value); void GetErrorValue(ref WpdKey key, out int value);
        void SetKeyValue(ref WpdKey key, ref WpdKey value); void GetKeyValue(ref WpdKey key, out WpdKey value);
        void SetBoolValue(ref WpdKey key, int value); void GetBoolValue(ref WpdKey key, out int value);
        void SetIUnknownValue(ref WpdKey key, IntPtr value); void GetIUnknownValue(ref WpdKey key, out IntPtr value);
        void SetGuidValue(ref WpdKey key, ref Guid value); [PreserveSig] int GetGuidValue(ref WpdKey key, out Guid value);
    }

    [ComImport, Guid("fd8878ac-d841-4d17-891c-e6829cdb6934"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IWpdResources
    {
        void GetSupportedResources(string id, out IWpdKeys keys);
        void GetResourceAttributes(string id, ref WpdKey key, out IWpdValues values);
        void GetStream([MarshalAs(UnmanagedType.LPWStr)] string id, ref WpdKey key, uint mode, ref uint optimalBufferSize, out IStream stream);
    }

    public sealed class WpdObject
    {
        public string Id, Name;
        public long Size;
        public bool IsFolder;
    }

    // One WPD session is owned by one STA thread. Object IDs remain valid when a later session
    // is opened for thumbnail or file transfer, as verified with the connected iPhone.
    public sealed class WpdSession : IDisposable
    {
        const string DeviceRoot = "DEVICE";
        static readonly Guid ManagerClass = new Guid("0af10cec-2ecd-4b92-9581-34f6ae0637f3");
        static readonly Guid DeviceClass = new Guid("728a21c5-3d9e-48d7-9810-864848f0f404");
        static readonly Guid ValuesClass = new Guid("0c15d503-d017-47ce-9016-7b3f978721cc");
        static readonly Guid ObjectProperties = new Guid("EF6B490D-5CD8-437A-AFFC-DA8B60EE4A3C");
        static readonly Guid FolderType = new Guid("27E2E392-A111-48E0-AB0C-E17705A05F85");
        static readonly WpdKey ObjectName = new WpdKey { Format = new Guid("EF6B490D-5CD8-437A-AFFC-DA8B60EE4A3C"), Id = 4 };
        static readonly WpdKey ObjectSize = new WpdKey { Format = new Guid("EF6B490D-5CD8-437A-AFFC-DA8B60EE4A3C"), Id = 11 };
        static readonly WpdKey OriginalName = new WpdKey { Format = new Guid("EF6B490D-5CD8-437A-AFFC-DA8B60EE4A3C"), Id = 12 };
        static readonly WpdKey ContentType = new WpdKey { Format = new Guid("EF6B490D-5CD8-437A-AFFC-DA8B60EE4A3C"), Id = 7 };
        static readonly WpdKey DefaultResource = new WpdKey { Format = new Guid("E81E79BE-34F0-41BF-B53F-F1A06AE87842"), Id = 0 };
        static readonly WpdKey ThumbnailResource = new WpdKey { Format = new Guid("C7C407BA-98FA-46B5-9960-23FEC124CFDE"), Id = 0 };

        readonly IWpdDevice device;
        readonly IWpdContent content;
        readonly IWpdProperties properties;
        readonly IWpdResources resources;
        public string DeviceId { get; private set; }

        WpdSession(string deviceId)
        {
            DeviceId = deviceId;
            device = (IWpdDevice)Activator.CreateInstance(Type.GetTypeFromCLSID(DeviceClass));
            IWpdValues client = (IWpdValues)Activator.CreateInstance(Type.GetTypeFromCLSID(ValuesClass));
            try { device.Open(deviceId, client); }
            finally { Release(client); }
            device.Content(out content);
            content.Properties(out properties);
            content.Transfer(out resources);
        }

        public static string FindAppleDeviceId()
        {
            object managerObject = null;
            try
            {
                managerObject = Activator.CreateInstance(Type.GetTypeFromCLSID(ManagerClass));
                var manager = (IWpdManager)managerObject;
                manager.RefreshDeviceList();
                uint count = 0; manager.GetDevices(null, ref count);
                if (count == 0) return null;
                var ids = new string[count]; manager.GetDevices(ids, ref count);
                foreach (var id in ids)
                    if (!String.IsNullOrEmpty(id) && id.IndexOf("vid_05ac", StringComparison.OrdinalIgnoreCase) >= 0) return id;
                return null;
            }
            finally { Release(managerObject); }
        }

        public static WpdSession Open(string deviceId) { return new WpdSession(deviceId); }
        public static WpdSession OpenApple() { string id = FindAppleDeviceId(); return id == null ? null : Open(id); }

        public List<string> Children(string parentId)
        {
            IWpdEnumIds enumerator;
            content.EnumObjects(0, parentId ?? DeviceRoot, null, out enumerator);
            var result = new List<string>();
            try
            {
                var batch = new string[256];
                while (true)
                {
                    uint fetched; int hr = enumerator.Next((uint)batch.Length, batch, out fetched);
                    for (int i = 0; i < fetched; i++) if (!String.IsNullOrEmpty(batch[i])) result.Add(batch[i]);
                    Array.Clear(batch, 0, batch.Length);
                    if (hr < 0) Marshal.ThrowExceptionForHR(hr);
                    if (hr != 0 || fetched == 0) break;
                }
            }
            finally { Release(enumerator); }
            return result;
        }

        public WpdObject ReadObject(string id)
        {
            IWpdValues values; properties.GetValues(id, null, out values);
            try
            {
                string name = ReadString(values, ObjectName);
                if (String.IsNullOrEmpty(name)) name = ReadString(values, OriginalName);
                ulong size = 0; var sizeKey = ObjectSize; values.GetUnsignedLargeIntegerValue(ref sizeKey, out size);
                Guid type = Guid.Empty; var typeKey = ContentType; values.GetGuidValue(ref typeKey, out type);
                return new WpdObject { Id = id, Name = name ?? "", Size = size > Int64.MaxValue ? 0 : (long)size, IsFolder = type == FolderType };
            }
            finally { Release(values); }
        }

        static string ReadString(IWpdValues values, WpdKey key)
        {
            string value; return values.GetStringValue(ref key, out value) == 0 ? value : null;
        }

        public Bitmap ReadThumbnail(string objectId)
        {
            using (var data = ReadResource(objectId, ThumbnailResource, 16 * 1024 * 1024))
            using (var image = Image.FromStream(data, false, true)) return new Bitmap(image);
        }

        public void CopyObject(string objectId, string destinationPath, long expectedSize)
        {
            uint optimal = 0; IStream stream = null; IntPtr readCount = Marshal.AllocHGlobal(sizeof(int));
            try
            {
                var key = DefaultResource;
                resources.GetStream(objectId, ref key, 0, ref optimal, out stream);
                int bufferSize = (int)Math.Max(64 * 1024, Math.Min(1024 * 1024, optimal == 0 ? 256 * 1024 : optimal));
                byte[] buffer = new byte[bufferSize]; long total = 0;
                using (var output = new FileStream(destinationPath, FileMode.Create, FileAccess.Write, FileShare.None, bufferSize))
                {
                    while (true)
                    {
                        Marshal.WriteInt32(readCount, 0); stream.Read(buffer, buffer.Length, readCount);
                        int got = Marshal.ReadInt32(readCount); if (got <= 0) break;
                        output.Write(buffer, 0, got); total += got;
                    }
                    output.Flush(true);
                }
                if (expectedSize > 0 && total != expectedSize) throw new IOException("WPD transfer size mismatch: expected " + expectedSize + ", received " + total + ".");
            }
            catch { try { if (File.Exists(destinationPath)) File.Delete(destinationPath); } catch { } throw; }
            finally { if (stream != null) Release(stream); Marshal.FreeHGlobal(readCount); }
        }

        MemoryStream ReadResource(string objectId, WpdKey resource, int limit)
        {
            uint optimal = 0; IStream stream = null; IntPtr readCount = Marshal.AllocHGlobal(sizeof(int));
            try
            {
                var key = resource; resources.GetStream(objectId, ref key, 0, ref optimal, out stream);
                int bufferSize = (int)Math.Max(4096, Math.Min(256 * 1024, optimal == 0 ? 64 * 1024 : optimal));
                var buffer = new byte[bufferSize]; var result = new MemoryStream();
                while (true)
                {
                    Marshal.WriteInt32(readCount, 0); stream.Read(buffer, buffer.Length, readCount);
                    int got = Marshal.ReadInt32(readCount); if (got <= 0) break;
                    if (result.Length + got > limit) throw new InvalidDataException("WPD thumbnail exceeded size limit.");
                    result.Write(buffer, 0, got);
                }
                result.Position = 0; return result;
            }
            catch { throw; }
            finally { if (stream != null) Release(stream); Marshal.FreeHGlobal(readCount); }
        }

        static void Release(object com)
        {
            if (com != null && Marshal.IsComObject(com)) try { Marshal.ReleaseComObject(com); } catch { }
        }

        public void Dispose()
        {
            Release(resources); Release(properties); Release(content);
            if (device != null) { try { device.Close(); } catch { } Release(device); }
        }
    }
}
