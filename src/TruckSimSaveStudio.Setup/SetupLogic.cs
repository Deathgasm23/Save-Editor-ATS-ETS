using System;
using System.Collections.Generic;
using System.Linq;

namespace TruckSimSaveStudio.Setup
{
    /// <summary>How the window and the hidden installer engine talk. Kept free of UI so the tests can use it.</summary>
    public static class SetupLogic
    {
        /// <summary>The application updates itself by running the installer silently; then no window is wanted.</summary>
        public static bool IsSilent(IEnumerable<string> args) => args.Any(a =>
            a.Equals("/SILENT", StringComparison.OrdinalIgnoreCase) || a.Equals("/VERYSILENT", StringComparison.OrdinalIgnoreCase));

        // Windows paths cannot contain quotes, so wrapping is all the escaping the engine needs.
        public static string Join(IEnumerable<string> args) =>
            string.Join(" ", args.Select(a => a.IndexOf(' ') >= 0 ? "\"" + a + "\"" : a));

        public static string? Option(IEnumerable<string> args, string name) => args
            .Where(a => a.StartsWith("/" + name + "=", StringComparison.OrdinalIgnoreCase))
            .Select(a => a.Substring(name.Length + 2)).FirstOrDefault();

        public static string InstallArguments(string folder, bool desktopIcon, string progressFile, string logFile) => Join(new[]
        {
            "/VERYSILENT", "/SUPPRESSMSGBOXES", "/NORESTART", "/LAUNCH=no",
            "/TASKS=" + (desktopIcon ? "desktopicon" : ""),
            "/DIR=" + folder, "/PROGRESS=" + progressFile, "/LOG=" + logFile,
        });
    }
}
