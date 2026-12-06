using System;
using System.IO;
using System.Linq;
using ImportarIPhone;

class WpdPersistentIdSmoke
{
    [STAThread]
    static int Main()
    {
        string deviceId = WpdSession.FindAppleDeviceId();
        if (deviceId == null) { Console.WriteLine("FAIL: Apple WPD device not found"); return 2; }

        using (var session = WpdSession.Open(deviceId))
        {
            WpdObject storage = session.Children("DEVICE").Select(session.ReadObject)
                .FirstOrDefault(x => x.Name.Equals("Internal Storage", StringComparison.OrdinalIgnoreCase));
            if (storage == null) { Console.WriteLine("FAIL: Internal Storage not found"); return 3; }
            WpdObject dcim = session.Children(storage.Id).Select(session.ReadObject)
                .FirstOrDefault(x => x.Name.Equals("DCIM", StringComparison.OrdinalIgnoreCase));
            string mediaParent = dcim == null ? storage.Id : dcim.Id;

            WpdObject sample = null;
            foreach (var folder in session.Children(mediaParent).Select(session.ReadObject)
                .Where(x => x.IsFolder).OrderByDescending(x => x.Name, StringComparer.OrdinalIgnoreCase))
            {
                sample = session.Children(folder.Id).Select(session.ReadObject)
                    .FirstOrDefault(x => !x.IsFolder && ".HEIC .HEIF .JPG .JPEG .PNG .MOV .MP4 .M4V .WEBP .AVIF".Contains(Path.GetExtension(x.Name).ToUpperInvariant()));
                if (sample != null) break;
            }
            if (sample == null) { Console.WriteLine("FAIL: no media object in newest folders"); return 5; }

            Console.WriteLine("Sample: " + sample.Name + "; persistent ID present=" + !String.IsNullOrEmpty(sample.PersistentUniqueId));
            if (String.IsNullOrEmpty(sample.PersistentUniqueId)) return 6;
            string current = session.ResolveObjectId(sample.PersistentUniqueId);
            bool same = String.Equals(current, sample.Id, StringComparison.Ordinal);
            Console.WriteLine("Persistent ID resolved=" + !String.IsNullOrEmpty(current) + "; matches this session=" + same);
            return String.IsNullOrEmpty(current) ? 7 : 0;
        }
    }
}
