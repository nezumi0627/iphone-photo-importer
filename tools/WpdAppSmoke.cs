using System;
using System.IO;
using System.Linq;
using ImportarIPhone;

class WpdAppSmoke
{
    static void Main()
    {
        try { Run(); }
        catch (Exception ex) { Console.WriteLine("Smoke failed: " + ex.GetType().FullName + " 0x" + ex.HResult.ToString("X8") + " " + ex.Message); Environment.ExitCode = 1; }
    }

    static void Run()
    {
        string deviceId = WpdSession.FindAppleDeviceId();
        if (deviceId == null) throw new Exception("No Apple WPD device found.");
        using (var session = WpdSession.Open(deviceId))
        {
            var roots = session.Children("DEVICE").Select(session.ReadObject).ToList();
            Console.WriteLine("root=" + String.Join(";", roots.Select(x => x.Name + "/" + x.IsFolder)));
            var storage = roots.First(x => x.Name.Equals("Internal Storage", StringComparison.OrdinalIgnoreCase));
            var folders = session.Children(storage.Id).Select(session.ReadObject).Where(x => x.IsFolder)
                .OrderByDescending(x => x.Name, StringComparer.OrdinalIgnoreCase).ToList();
            Console.WriteLine("WPD folder count=" + folders.Count + "; newest=" + String.Join(",", folders.Take(5).Select(x => x.Name)));
            var november = folders.FirstOrDefault(x => x.Name.Equals("202611_a", StringComparison.OrdinalIgnoreCase));
            if (november != null)
            {
                var novemberItems = session.Children(november.Id).Select(session.ReadObject).ToList();
                Console.WriteLine("202611_a direct objects=" + novemberItems.Count + "; named media=" + novemberItems.Count(x => !x.IsFolder && !String.IsNullOrEmpty(x.Name) && x.Size > 0));
            }

            var newest = folders.First();
            var children = session.Children(newest.Id).Select(session.ReadObject).ToList();
            Console.WriteLine("newest direct objects=" + children.Count + " folders=" + children.Count(x => x.IsFolder) + " empty_names=" + children.Count(x => String.IsNullOrEmpty(x.Name)) + " extensions=" + String.Join(",", children.Where(x => !x.IsFolder).GroupBy(x => Path.GetExtension(x.Name).ToUpperInvariant()).OrderByDescending(g => g.Count()).Select(g => g.Key + ":" + g.Count())));
            var files = children
                .Where(x => !x.IsFolder && x.Size > 0 && new[] { ".HEIC", ".HEIF", ".JPG", ".JPEG", ".PNG", ".GIF", ".DNG", ".TIF", ".TIFF", ".WEBP", ".MOV", ".MP4", ".M4V", ".AVI", ".3GP" }
                    .Contains(Path.GetExtension(x.Name).ToUpperInvariant())).ToList();
            Console.WriteLine(newest.Name + " media count=" + files.Count);

            bool thumbnail = false;
            foreach (var file in files.Take(20))
            {
                try { using (var image = session.ReadThumbnail(file.Id)) { Console.WriteLine("Thumbnail OK: " + file.Name + " " + image.Width + "x" + image.Height); thumbnail = true; break; } }
                catch { }
            }
            if (!thumbnail) throw new Exception("No thumbnail could be read from the newest folder.");

            var sample = files.OrderBy(x => x.Size).First();
            string temp = Path.Combine(Path.GetTempPath(), "iphone-wpd-smoke-" + Guid.NewGuid().ToString("N") + Path.GetExtension(sample.Name));
            try
            {
                session.CopyObject(sample.Id, temp, 0);
                var info = new FileInfo(temp);
                bool imageValid = false;
                try { using (var image = System.Drawing.Image.FromFile(temp)) imageValid = image.Width > 0 && image.Height > 0; } catch { }
                Console.WriteLine("WPD stream copy: " + sample.Name + " metadata=" + sample.Size + " stream=" + info.Length + " image_valid=" + imageValid);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }
    }
}
