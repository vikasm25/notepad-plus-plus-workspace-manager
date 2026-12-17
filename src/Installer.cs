using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

internal static class Installer
{
    private const string ProductName = "Notepad++ Workspace Manager";
    private const string LauncherName = "Workspace.exe";
    private const string ResourceName = "Workspace.exe";

    [DllImport("shell32.dll")]
    private static extern void SHChangeNotify(uint eventId, uint flags, IntPtr item1, IntPtr item2);

    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new SetupWindow());
    }

    private static string InstallProduct()
    {
        if (Process.GetProcessesByName("Workspace").Length != 0)
            throw new InvalidOperationException("Close any open Workspace.exe window, then run the installer again.");

        string runtime = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Notepad++ Workspaces");
        string executable = Path.Combine(runtime, LauncherName);
        string temporary = executable + ".new";

        Directory.CreateDirectory(runtime);
        using (Stream source = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName))
        {
            if (source == null)
                throw new InvalidOperationException("The installer package is missing its bundled Workspace.exe.");
            using (FileStream destination = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
                source.CopyTo(destination);
        }

        if (File.Exists(executable))
            File.Copy(temporary, executable, true);
        else
            File.Move(temporary, executable);
        if (File.Exists(temporary)) File.Delete(temporary);

        RegisterMenu(executable, @"Directory\shell\NotepadPlusPlusWorkspace", "%1\\.", true);
        RegisterMenu(executable, @"Directory\Background\shell\NotepadPlusPlusWorkspace", "%V\\.", false);

        SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
        return executable;
    }

    private static void RegisterMenu(string executable, string subKey, string argument, bool multiSelect)
    {
        string path = @"Software\Classes\" + subKey;
        using (RegistryKey menu = Registry.CurrentUser.CreateSubKey(path))
        {
            if (menu == null) throw new IOException("Could not create the File Explorer menu entry.");
            menu.SetValue("", "Open with Notepad++", RegistryValueKind.String);
            menu.SetValue("Icon", "\"" + executable + "\",0", RegistryValueKind.String);
            if (multiSelect)
                menu.SetValue("MultiSelectModel", "Single", RegistryValueKind.String);
        }

        using (RegistryKey command = Registry.CurrentUser.CreateSubKey(path + @"\command"))
        {
            if (command == null) throw new IOException("Could not create the File Explorer menu command.");
            command.SetValue("", "\"" + executable + "\" \"" + argument + "\"", RegistryValueKind.String);
        }
    }

    private sealed class SetupWindow : Form
    {
        private readonly Button installButton;
        private readonly Label statusLabel;

        internal SetupWindow()
        {
            Text = ProductName + " Setup";
            Width = 520;
            Height = 295;
            MinimumSize = Size;
            MaximumSize = Size;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            MinimizeBox = false;

            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch { }

            Label heading = new Label();
            heading.Text = "Install Notepad++ Workspace Manager";
            heading.Font = new Font(Font, FontStyle.Bold);
            heading.SetBounds(24, 22, 450, 30);
            Controls.Add(heading);

            Label details = new Label();
            details.Text = "This will add Open with Notepad++ to File Explorer for folders. " +
                "Workspace settings and session files are stored in your Windows user profile, " +
                "outside your project folders. No administrator permission is required.";
            details.SetBounds(24, 62, 450, 78);
            Controls.Add(details);

            statusLabel = new Label();
            statusLabel.Text = "Ready to install.";
            statusLabel.SetBounds(24, 151, 450, 34);
            Controls.Add(statusLabel);

            installButton = new Button();
            installButton.Text = "Install";
            installButton.SetBounds(286, 202, 90, 30);
            installButton.Click += InstallClicked;
            Controls.Add(installButton);

            Button closeButton = new Button();
            closeButton.Text = "Close";
            closeButton.DialogResult = DialogResult.Cancel;
            closeButton.Click += delegate { Close(); };
            closeButton.SetBounds(384, 202, 90, 30);
            Controls.Add(closeButton);
            AcceptButton = installButton;
            CancelButton = closeButton;
        }

        private void InstallClicked(object sender, EventArgs e)
        {
            installButton.Enabled = false;
            statusLabel.Text = "Installing for the current Windows user...";
            try
            {
                string executable = InstallProduct();
                statusLabel.Text = "Installation completed successfully.";
                MessageBox.Show(this,
                    "Installed successfully.\r\n\r\nRight-click a project folder and choose Open with Notepad++. " +
                    "On Windows 11, check Show more options.\r\n\r\nLauncher: " + executable,
                    ProductName + " Setup", MessageBoxButtons.OK, MessageBoxIcon.Information);
                installButton.Text = "Installed";
            }
            catch (Exception ex)
            {
                statusLabel.Text = "Installation failed. See the error message.";
                installButton.Enabled = true;
                MessageBox.Show(this, ex.Message, ProductName + " Setup", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
