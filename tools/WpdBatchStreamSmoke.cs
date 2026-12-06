using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using ImportarIPhone;

class WpdBatchStreamSmoke
{
    [STAThread]
    static int Main()
    {
        string deviceId = WpdSession.FindAppleDeviceId();
        if (deviceId == null) { Console.WriteLine("FAIL: Apple WPD device not found"); return 2; }
        string folder = Path.Combine(Path.GetTempPath(), "WpdBatchStreamSmoke");
        Directory.CreateDirectory(folder);
        try
        {
            using (var session = WpdSession.Open(deviceId))
            {
                WpdObject storage = session.Children("DEVICE").Select(session.ReadObject)
                    .FirstOrDefault(x => x.Name.Equals("Internal Storage", StringComparison.OrdinalIgnoreCase));
                if (storage == null) { Console.WriteLine("FAIL: Internal Storage not found"); return 3; }
                var candidates = new List<WpdObject>();
                foreach (var month in session.Children(storage.Id).Select(session.ReadObject)
                    .Where(x => x.IsFolder).OrderByDescending(x => x.Name, StringComparer.OrdinalIgnoreCase))
                {
                    candidates = session.Children(month.Id).Select(session.ReadObject)
                        .Where(IsMedia).Take(25).ToList();
                    if (candidates.Count > 0) break;
                }
                if (candidates.Count == 0) { Console.WriteLine("FAIL: media not found in newest folder"); return 4; }

                int failures = 0;
                foreach (var item in candidates)
                {
                    try
                    {
                        string currentId = session.ResolveObjectId(item.PersistentUniqueId);
                        var current = session.ReadObject(currentId);
                        Console.WriteLine("MAP " + item.Name + " expected=" + item.Size + " resolved=" + current.Name + " resolvedSize=" + current.Size +
                            " puidMatch=" + String.Equals(item.PersistentUniqueId, current.PersistentUniqueId, StringComparison.Ordinal));
                        string path = Path.Combine(folder, item.Name);
                        session.CopyObject(currentId, path, item.Size);
                        Console.WriteLine("COPY OK " + item.Name + " bytes=" + new FileInfo(path).Length);
                    }
                    catch (Exception ex)
                    {
                        failures++;
                        Console.WriteLine("COPY FAIL " + item.Name + " HRESULT=0x" + ex.HResult.ToString("X8") + " " + ex.GetType().Name + ": " + ex.Message);
                    }
                }
                Console.WriteLine("RESULT " + candidates.Count + " files, " + failures + " failed");
                return failures == 0 ? 0 : 5;
            }
        }
        finally
        {
            try { foreach (string f in Directory.GetFiles(folder)) File.Delete(f); Directory.Delete(folder, true); } catch { }
        }
    }

    static bool IsMedia(WpdObject item)
    {
        if (item.IsFolder) return false;
        string ext = Path.GetExtension(item.Name).ToUpperInvariant();
        return ".HEIC .HEIF .JPG .JPEG .PNG .MOV .MP4 .M4V .WEBP .AVIF".Contains(ext);
    }
}
