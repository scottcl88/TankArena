using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Windows.Forms;

internal static class PortableLauncher
{
    [STAThread]
    private static int Main(string[] args)
    {
        string folder = Path.Combine(Path.GetTempPath(), "TankArena-" + Path.GetRandomFileName());
        bool created = false;
        try
        {
            if (Directory.Exists(folder))
                throw new IOException("Could not reserve a temporary game folder.");
            Directory.CreateDirectory(folder);
            created = true;
            string root = Path.GetFullPath(folder) + Path.DirectorySeparatorChar;
            using (var payload = Assembly.GetExecutingAssembly().GetManifestResourceStream("Payload"))
            using (var archive = new ZipArchive(payload, ZipArchiveMode.Read))
            {
                foreach (var entry in archive.Entries)
                {
                    string target = Path.GetFullPath(Path.Combine(root, entry.FullName));
                    if (!target.StartsWith(root, StringComparison.OrdinalIgnoreCase)
                        || entry.Name.Length == 0 || target.Substring(root.Length).Contains(":"))
                        throw new InvalidDataException("Unexpected path in the game package.");
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    entry.ExtractToFile(target);
                }
            }

            var start = new ProcessStartInfo(Path.Combine(root, "TankArena.exe"))
            {
                WorkingDirectory = root,
                UseShellExecute = false,
                Arguments = args.Length == 1 && args[0] == "--smoke-test" ? "--quit-after 120" : ""
            };
            using (var game = Process.Start(start))
            {
                game.WaitForExit();
                if (game.ExitCode != 0)
                    throw new InvalidOperationException("The game exited with code " + game.ExitCode + ".");
            }
            return 0;
        }
        catch (Exception error)
        {
            if (args.Length != 1 || args[0] != "--smoke-test")
                MessageBox.Show(error.Message, "TankArena could not start", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
        finally
        {
            try { if (created) Directory.Delete(folder, true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
