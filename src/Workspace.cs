using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using System.Xml.Linq;
using System.Linq;
using System.Globalization;
using Microsoft.Win32;

internal static class Workspace
{
    static string FindEditor()
    {
        string[] candidates =
        {
            Registry.GetValue(@"HKEY_CURRENT_USER\SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\notepad++.exe", "", null) as string,
            Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\notepad++.exe", "", null) as string,
            Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\App Paths\notepad++.exe", "", null) as string,
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Notepad++", "notepad++.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Notepad++", "notepad++.exe")
        };
        foreach (string candidate in candidates)
        {
            if (!String.IsNullOrWhiteSpace(candidate))
            {
                string path = candidate.Trim().Trim('"');
                if (File.Exists(path)) return path;
            }
        }
        throw new FileNotFoundException("Could not locate Notepad++. Install it and try again.");
    }

    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr handle);
    [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr handle, int command);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr handle);

    static string Identity(string path)
    {
        using (var sha = SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(path.ToUpperInvariant())), 0, 16).Replace("-", "");
    }

    // Keep the normal editor's preferences, but never import its history or tabs.
    static void Prepare(string profile, string path)
    {
        string normal = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Notepad++");
        string config = Path.Combine(profile, "config.xml");
        bool first = !File.Exists(config);
        var doc = XDocument.Load(first ? Path.Combine(normal,"config.xml") : config);
        if (first)
        {
            foreach (string name in new[]{"History","FindHistory","FileBrowser","ProjectPanels"})
                doc.Root.Elements(name).Remove();
            foreach (string name in new[]{"shortcuts.xml","contextMenu.xml","stylers.xml","langs.xml","userDefineLang.xml"})
                if (File.Exists(Path.Combine(normal,name)))
                    File.Copy(Path.Combine(normal,name), Path.Combine(profile,name), true);
            foreach (string name in new[]{"themes","userDefineLangs"})
            {
                string source = Path.Combine(normal,name);
                if (!Directory.Exists(source)) continue;
                string dest = Directory.CreateDirectory(Path.Combine(profile,name)).FullName;
                foreach(string file in Directory.GetFiles(source,"*.xml"))
                    File.Copy(file,Path.Combine(dest,Path.GetFileName(file)),true);
            }
            File.WriteAllText(Path.Combine(profile,"folder.txt"), path, Encoding.UTF8);
        }
        var gui = doc.Root.Element("GUIConfigs");
        var remember = gui.Elements("GUIConfig").First(e => (string)e.Attribute("name") == "RememberLastSession");
        var multi = gui.Elements("GUIConfig").First(e => (string)e.Attribute("name") == "multiInst");
        // Restore the native tree from the profile. The command-line folder
        // switch would rebuild it from scratch, discarding the expanded nodes.
        var tree = new XElement("FileBrowser", new XAttribute("latestSelectedItem", path),
            new XElement("root", new XAttribute("foldername", path),
                new XElement("expanded", new XAttribute("path", path))));
        var previous = doc.Root.Element("FileBrowser");
        var docks = gui.Elements("GUIConfig").First(e => (string)e.Attribute("name") == "DockingManager");
        var panel = docks.Elements("PluginDlg").FirstOrDefault(e =>
            (string)e.Attribute("pluginName") == "Notepad++::InternalFunction" && (string)e.Attribute("id") == "44085");
        if (first || remember.Value != "yes" || (string)multi.Attribute("setting") != "0" ||
            !XNode.DeepEquals(previous,tree) || panel == null || (string)panel.Attribute("isVisible") != "yes")
        {
            if (previous == null) doc.Root.Add(tree);
            else previous.ReplaceWith(tree);
            if (panel == null)
            {
                panel = new XElement("PluginDlg", new XAttribute("pluginName","Notepad++::InternalFunction"),
                    new XAttribute("id","44085"), new XAttribute("curr","0"), new XAttribute("prev","-1"));
                docks.AddFirst(panel);
            }
            panel.SetAttributeValue("isVisible","yes");
            remember.Value = "yes";
            // Force a separate process with -multiInst, not the preference which
            // disables session restore for subsequent instances.
            multi.SetAttributeValue("setting", "0");
            if (first)
                gui.Elements("GUIConfig").First(e => (string)e.Attribute("name") == "Backup").SetAttributeValue("isSnapshotMode","no");
            doc.Save(config + ".tmp");
            if (first) File.Move(config + ".tmp",config);
            else File.Replace(config + ".tmp",config,null);
        }
    }

    static bool Activate(string marker)
    {
        if (!File.Exists(marker)) return false;
        var fields = File.ReadAllLines(marker);
        int pid;
        if (fields.Length != 2 || !Int32.TryParse(fields[0], out pid)) return false;
        Process p;
        try { p = Process.GetProcessById(pid); }
        catch (ArgumentException) { return false; }
        using (p)
        {
            if (p.HasExited || p.ProcessName != "notepad++" ||
                p.StartTime.ToUniversalTime().Ticks.ToString(CultureInfo.InvariantCulture) != fields[1]) return false;
            for (int i = 0; i < 50 && !p.HasExited; i++)
            {
                p.Refresh();
                IntPtr h = p.MainWindowHandle;
                if (h != IntPtr.Zero)
                {
                    if (IsIconic(h)) ShowWindowAsync(h,9);
                    SetForegroundWindow(h);
                    return true;
                }
                Thread.Sleep(100);
            }
            return !p.HasExited;
        }
    }

    [STAThread]
    static int Main(string[] args)
    {
        try
        {
            string editor = FindEditor();
            if (args.Length != 1 || !Directory.Exists(args[0]) || !Path.IsPathRooted(args[0]))
                throw new ArgumentException("Choose an existing folder in File Explorer.");
            string path = new DirectoryInfo(args[0]).FullName;
            if (path.Length > Path.GetPathRoot(path).Length) path = path.TrimEnd('\\');
            string id = Identity(path);
            string profile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Profiles", id);
            using (var gate = new Mutex(false, @"Local\NppFolder_" + id))
            {
                try { if (!gate.WaitOne(12000)) throw new TimeoutException("This workspace is still opening."); }
                catch (AbandonedMutexException) {}
                try
                {
                    Directory.CreateDirectory(profile);
                    string marker = Path.Combine(profile, "instance.txt");
                    if (Activate(marker)) return 0;
                    Prepare(profile,path);
                    string arguments = "-multiInst -settingsDir=\"" + profile + "\"";
                    var start = new ProcessStartInfo(editor, arguments) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(editor) };
                    using (var p = Process.Start(start))
                        File.WriteAllLines(marker, new[]{p.Id.ToString(), p.StartTime.ToUniversalTime().Ticks.ToString(CultureInfo.InvariantCulture)});
                }
                finally { gate.ReleaseMutex(); }
            }
            return 0;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Notepad++ workspace", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }
}
