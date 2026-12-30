using System.Diagnostics;
using System.Text.Json;

namespace Conflumix.Testing;

// Language adapter to the same PowerShell/DPAPI store. Never log process output.
internal static class LocalDemoCredentials
{
    internal static Dictionary<string,string> Load(string role,string demoRoot)
    {
        if(role is not ("community" or "professional" or "haven"))throw new ArgumentException("Unknown credential role.");
        var values=File.ReadAllLines(Path.Combine(demoRoot,".env")).Where(x=>!string.IsNullOrWhiteSpace(x)&&!x.StartsWith('#')&&x.Contains('='))
            .Select(x=>x.Split('=',2)).Where(x=>x[0].Trim()!="DEMO_PASSWORD").ToDictionary(x=>x[0].Trim(),x=>x[1].Trim());
        var repo=values.GetValueOrDefault("CONFLUMIX_REPO")??Directory.GetCurrentDirectory();
        var start=new ProcessStartInfo("powershell.exe"){RedirectStandardOutput=true,RedirectStandardError=true,UseShellExecute=false,CreateNoWindow=true};
        foreach(var argument in new[]{"-NoProfile","-NonInteractive","-ExecutionPolicy","Bypass","-File",Path.Combine(repo,"scripts","Read-ConflumixDemoCredential.ps1"),"-Role",role})start.ArgumentList.Add(argument);
        using var process=Process.Start(start)??throw new InvalidOperationException("Credential reader unavailable.");
        var stdout=process.StandardOutput.ReadToEndAsync();var stderr=process.StandardError.ReadToEndAsync();
        if(!process.WaitForExit(30000)){process.Kill();throw new InvalidOperationException("Credential reader timed out.");}
        Task.WaitAll(stdout,stderr);
        if(process.ExitCode!=0)throw new InvalidOperationException("Approved DPAPI credential unavailable under this Windows user.");
        var credential=JsonSerializer.Deserialize<Dictionary<string,string>>(stdout.Result)??throw new InvalidOperationException("Invalid local credential.");
        foreach(var key in new[]{"DEMO_EMAIL","DEMO_PASSWORD"})values[key]=credential.GetValueOrDefault(key)??throw new InvalidOperationException("Incomplete local credential.");
        return values;
    }
}
