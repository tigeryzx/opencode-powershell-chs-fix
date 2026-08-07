using System;
using System.Diagnostics;
using System.Text;

class PSWrap
{
    static int Main(string[] args)
    {
        try { Console.OutputEncoding = Encoding.UTF8; } catch { }
        try { Console.InputEncoding = Encoding.UTF8; } catch { }

        string windir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        string ps = windir + "\\System32\\WindowsPowerShell\\v1.0\\powershell.exe";

        if (args.Length == 0)
        {
            return RunShell(ps, "-NoLogo -NoProfile");
        }

        int i;
        for (i = 0; i < args.Length; i++)
        {
            if (string.Equals(args[i], "-Command", StringComparison.OrdinalIgnoreCase)) break;
        }
        if (i >= args.Length - 1)
        {
            return RunShell(ps, "-NoLogo -NoProfile");
        }

        StringBuilder sb = new StringBuilder();
        for (int j = i + 1; j < args.Length; j++)
        {
            if (sb.Length > 0) sb.Append(' ');
            sb.Append(args[j]);
        }
        string cmd = sb.ToString();

        string full = "$ProgressPreference='SilentlyContinue';" +
            "$OutputEncoding=[System.Text.UTF8Encoding]::new();" +
            "$PSDefaultParameterValues['Get-Content:Encoding']='UTF8';" +
            "$PSDefaultParameterValues['Set-Content:Encoding']='UTF8';" +
            "$PSDefaultParameterValues['Add-Content:Encoding']='UTF8';" +
            "$PSDefaultParameterValues['Out-File:Encoding']='UTF8';" +
            "$PSDefaultParameterValues['Import-Csv:Encoding']='UTF8';" +
            "$PSDefaultParameterValues['Export-Csv:Encoding']='UTF8';" +
            " " + cmd;
        string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(full));
        return RunShell(ps, "-NoLogo -NoProfile -NonInteractive -EncodedCommand " + encoded);
    }

    static int RunShell(string exe, string arguments)
    {
        ProcessStartInfo psi = new ProcessStartInfo();
        psi.FileName = exe;
        psi.UseShellExecute = false;
        psi.Arguments = arguments;
        using (Process p = Process.Start(psi))
        {
            p.WaitForExit();
            return p.ExitCode;
        }
    }
}
