using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;

namespace TruckSimSaveStudio.Setup
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            if (SetupLogic.IsSilent(args))
            {
                using var engine = new Engine();
                using var process = engine.Start(SetupLogic.Join(args));
                process.WaitForExit();
                return process.ExitCode;
            }
            return new Application().Run(new SetupWindow(SetupLogic.Option(args, "DIR")));
        }

        public static string Metadata(string key) => typeof(Program).Assembly
            .GetCustomAttributes<AssemblyMetadataAttribute>().First(a => a.Key == key).Value;
    }

    /// <summary>The embedded installer, unpacked to a folder of its own that is removed afterwards.</summary>
    internal sealed class Engine : IDisposable
    {
        public string Folder { get; } = Path.Combine(Path.GetTempPath(), "TSSS-Setup-" + Guid.NewGuid().ToString("N"));

        public Process Start(string arguments)
        {
            Directory.CreateDirectory(Folder);
            var path = Path.Combine(Folder, "engine.exe");
            using (var source = typeof(Engine).Assembly.GetManifestResourceStream("engine.exe")
                ?? throw new InvalidOperationException("This installer was built without its content."))
            using (var target = File.Create(path))
                source.CopyTo(target);
            return Process.Start(new ProcessStartInfo(path, arguments) { UseShellExecute = false })!;
        }

        public void Dispose()
        {
            try { Directory.Delete(Folder, true); }
            catch (IOException) { } // the engine may still be closing; Windows cleans the temp folder
            catch (UnauthorizedAccessException) { }
        }
    }
}
