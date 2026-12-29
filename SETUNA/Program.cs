using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Forms;
using com.clearunit;

namespace SETUNA
{
    // Token: 0x02000086 RID: 134
    internal static class Brand
    {
        private static Stream Resource(string name) =>
            typeof(Brand).Assembly.GetManifestResourceStream("PSETUNA." + name);

        public static readonly System.Drawing.Icon AppIcon = new System.Drawing.Icon(Resource("Icon"));
        public static readonly System.Drawing.Image Mascot = System.Drawing.Image.FromStream(Resource("Mascot"));
    }

    internal static class Program
    {
        // Token: 0x0600046B RID: 1131 RVA: 0x0001CA08 File Offset: 0x0001AC08
        [STAThread]
        private static void Main(string[] args)
        {
            AppDomain.CurrentDomain.AssemblyResolve += ResolveLibrary;
            Run(args);
        }

        private static Assembly ResolveLibrary(object sender, ResolveEventArgs args)
        {
            var name = new AssemblyName(args.Name).Name;
            using (var stream = typeof(Program).Assembly.GetManifestResourceStream("PSETUNA.Lib." + name + ".dll"))
            {
                if (stream == null) return null;
                using (var reader = new BinaryReader(stream))
                    return Assembly.Load(reader.ReadBytes((int)stream.Length));
            }
        }

        // Resolve embedded dependencies before the JIT compiles startup code.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Run(string[] args)
        {
            // 不是Win10周年更新版本及以上的，设置DPI感知
            var osVersion = Environment.OSVersion.Version;
            if (osVersion == null || osVersion.Major < 10 || osVersion.Build < 14393)
            {
                SETUNA.Main.WindowsAPI.SetProcessDPIAware();
            }

            var instance = SingletonApplication.GetInstance(Application.ProductVersion, args);
            if (instance.Register())
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                var mainform = new Mainform();
                instance.AddSingletonFormListener(mainform);
                mainform.CommandRun(args);
                Application.Run(mainform);
            }
        }
    }
}
