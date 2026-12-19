using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;
[assembly:AssemblyVersion("0.2.0.0")]
internal class Setup
{
    const string Name = "Bars Neo";
    static string Folder(Environment.SpecialFolder f)
    {
        return Environment.GetFolderPath(f);
    }
    static string Put(string dir, string name)
    {
        return Path.Combine(dir, name);
    }
    static void Replace(string incoming, string file)
    {
        if (File.Exists(file))
            File.Replace(incoming, file, file + ".prior");
        else
            File.Move(incoming, file);
    }
    static void Restore(string file, bool existed)
    {
        if (File.Exists(file + ".prior"))
            File.Replace(file + ".prior", file, null);
        else if (!existed)
            File.Delete(file);
    }
    [STAThread]
    static int Main(string[] args)
    {
        bool qa = Array.IndexOf(args, "--test") >= 0, remove = Array.IndexOf(args, "--remove") >= 0;
        string id = qa ? "BarsNeoTestOnly" : "BarsNeo";
        string root = Put(Folder(Environment.SpecialFolder.LocalApplicationData), @"Programs\" + id);
        string exe = Put(root, "BarsNeo.exe"), manager = Put(root, "Maintenance.exe"),
               self = Assembly.GetExecutingAssembly().Location;
        string label = qa ? "Bars Neo Installer Test" : Name;
        string link = Put(Folder(Environment.SpecialFolder.Programs), label + ".lnk");
        string reg = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\" + id;
        string marker = Put(root, "neo.owner");
        try
        {
            if (!qa && MessageBox.Show(remove ? "Remove Bars Neo and keep your profiles?"
                                              : "Install or update Bars Neo for your Windows account? " +
                                                    "Close any running copy first.",
                                       Name, MessageBoxButtons.OKCancel,
                                       MessageBoxIcon.Information) != DialogResult.OK)
                return 1;
            if (Directory.Exists(root) && ((File.GetAttributes(root) & FileAttributes.ReparsePoint) != 0 ||
                                           !File.Exists(marker) || File.ReadAllText(marker) != id))
                throw new IOException("This folder belongs to another installation. " + root);
            if (remove && !File.Exists(marker))
                return 0;
            if (!Directory.Exists(root) && File.Exists(link))
                throw new IOException("An unrelated shortcut already exists.");
            foreach (var p in Process.GetProcessesByName("BarsNeo"))
                using (p)
                {
                    if (String.Equals(p.MainModule.FileName, exe, StringComparison.OrdinalIgnoreCase))
                        throw new IOException("Choose Exit Bars Neo in the system tray first.");
                }
            if (remove)
            {
                File.Delete(exe);
                File.Delete(link);
                Registry.CurrentUser.DeleteSubKeyTree(reg, false);
                if (!String.Equals(self, manager, StringComparison.OrdinalIgnoreCase))
                {
                    File.Delete(manager);
                    File.Delete(marker);
                    if (Directory.GetFileSystemEntries(root).Length == 0)
                        Directory.Delete(root);
                }
                else
                {
                    // The running maintenance image is locked until this process exits.
                    string clean =
                        "Start-Sleep -Milliseconds 900; $d=Join-Path $env:LOCALAPPDATA 'Programs\\" + id +
                        "'; if ((Get-Content -LiteralPath (Join-Path $d 'neo.owner') -Raw) -eq '" + id +
                        ("') {Remove-Item -LiteralPath (Join-Path $d 'Maintenance.exe'); Remove-Item " +
                         "-LiteralPath (Join-Path $d 'neo.owner'); if(-not (Get-ChildItem -Force " +
                         "-LiteralPath $d)){[IO.Directory]::Delete($d)}}");
                    Process.Start(new ProcessStartInfo(
                        Put(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"),
                        "-NoProfile -NonInteractive -EncodedCommand " +
                            Convert.ToBase64String(System.Text.Encoding.Unicode.GetBytes(
                                clean))) { UseShellExecute = false, CreateNoWindow = true });
                }
                return 0;
            }
            Directory.CreateDirectory(root);
            File.WriteAllText(marker, id);
            string temp = Put(root, Guid.NewGuid().ToString("N"));
            bool had = File.Exists(exe), old = File.Exists(manager);
            try
            {
                using (var src = Assembly.GetExecutingAssembly().GetManifestResourceStream("Neo")) using (
                    var dest = File.Open(temp, FileMode.CreateNew, FileAccess.Write)) src.CopyTo(dest);
                if (AssemblyName.GetAssemblyName(temp).Name != "BarsNeo")
                    throw new InvalidDataException("Invalid app payload.");
                File.Copy(self, temp + ".setup");
                Replace(temp, exe);
                try
                {
                    Replace(temp + ".setup", manager);
                    dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
                    dynamic shortcut = shell.CreateShortcut(link);
                    shortcut.TargetPath = exe;
                    shortcut.WorkingDirectory = root;
                    shortcut.IconLocation = exe + ",0";
                    shortcut.Save();
                    using (var r = Registry.CurrentUser.CreateSubKey(reg))
                    {
                        r.SetValue("DisplayName", label);
                        r.SetValue("DisplayIcon", exe);
                        r.SetValue("InstallLocation", root);
                        r.SetValue("DisplayVersion",
                                   Assembly.GetExecutingAssembly().GetName().Version.ToString(3));
                        r.SetValue("UninstallString", "\"" + manager + "\" --remove" + (qa ? " --test" : ""));
                        r.SetValue("NoModify", 1);
                        r.SetValue("NoRepair", 1);
                    }
                }
                catch
                {
                    Restore(exe, had);
                    Restore(manager, old);
                    if (!had)
                        File.Delete(link);
                    throw;
                }
                File.Delete(exe + ".prior");
                File.Delete(manager + ".prior");
            }
            finally
            {
                File.Delete(temp);
                File.Delete(temp + ".setup");
            }
            if (!qa)
                MessageBox.Show("Installed. Open Bars Neo from Start.", Name);
            return 0;
        }
        catch (Exception e)
        {
            if (!qa)
                MessageBox.Show(e.Message, Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            else
                Console.Error.WriteLine(e);
            return 2;
        }
    }
}
