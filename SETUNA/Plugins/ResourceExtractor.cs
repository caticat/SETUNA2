using System;
using System.IO;
using System.Runtime.InteropServices;

namespace SETUNA.Plugins
{
    public static class ResourceExtractor
    {
        private static readonly Lazy<IntPtr> WebP = new Lazy<IntPtr>(LoadWebP);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr LoadLibrary(string path);

        public static void ExtractWebP()
        {
            if (WebP.Value == IntPtr.Zero) throw new DllNotFoundException("WebP");
        }

        private static IntPtr LoadWebP()
        {
            var assembly = typeof(ResourceExtractor).Assembly;
            var directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Pan", "Native", assembly.ManifestModule.ModuleVersionId.ToString());
            Directory.CreateDirectory(directory);
            var name = IntPtr.Size == 8 ? "libwebp_x64.dll" : "libwebp_x86.dll";
            var path = Path.Combine(directory, name);
            using (var input = assembly.GetManifestResourceStream("SETUNA.Plugins." + name))
            using (var output = File.Create(path))
                input.CopyTo(output);
            return LoadLibrary(path);
        }
    }
}
