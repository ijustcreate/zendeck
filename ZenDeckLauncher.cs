using System;
using System.Diagnostics;
using System.IO;

internal static class ZenDeckLauncher
{
    [STAThread]
    private static void Main()
    {
        var project = Path.Combine(AppContext.BaseDirectory, "ZenDeck", "ZenDeck.csproj");
        if (!File.Exists(project))
        {
            System.Windows.Forms.MessageBox.Show(
                $"ZenDeck project was not found:\n{project}",
                "ZenDeck",
                System.Windows.Forms.MessageBoxButtons.OK,
                System.Windows.Forms.MessageBoxIcon.Error);
            return;
        }

        Process.Start(new ProcessStartInfo("dotnet")
        {
            Arguments = $"run --project \"{project}\" -p:Platform=x64 --no-build",
            WorkingDirectory = Path.GetDirectoryName(project)!,
            UseShellExecute = false,
            CreateNoWindow = true
        });
    }
}
