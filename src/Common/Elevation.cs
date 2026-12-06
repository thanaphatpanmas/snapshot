using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Windows.Forms;

// Uses Windows consent for elevation and lets a normal launch signal the elevated tray app.
static class Elevation
{
    // Marks a copy started by another copy: it waits for that one to quit and never restarts itself again.
    public const string RestartArgument = "--restart";
    const int ErrorCancelled = 1223; // the user said No to the administrator prompt

    public static bool IsElevated
    {
        get
        {
            using (WindowsIdentity identity = WindowsIdentity.GetCurrent())
                return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
        }
    }

    public static bool IsRestart(string[] args)
    {
        return args.Any(argument => argument.Equals(RestartArgument, StringComparison.OrdinalIgnoreCase));
    }

    // A restarted copy never asks again, so a prompt that can't elevate (UAC off for a standard user) can't loop.
    public static bool ShouldRestartElevated(bool runAsAdministrator, bool isElevated, string[] args)
    {
        return runAsAdministrator && !isElevated && !IsRestart(args);
    }

    public static string RestartArguments(string[] args)
    {
        return string.Join(" ", args.Where(argument => !argument.Equals(RestartArgument, StringComparison.OrdinalIgnoreCase)).Concat(new[] { RestartArgument }).ToArray());
    }

    // Shows the administrator prompt; returns false if it was declined.
    public static bool TryStartElevated(string arguments)
    {
        return TryStartElevated(new ProcessStartInfo(Application.ExecutablePath, arguments));
    }

    public static bool TryStartElevated(ProcessStartInfo start)
    {
        start.UseShellExecute = true;
        start.Verb = "runas";
        try
        {
            using (Process.Start(start)) { }
            return true;
        }
        catch (Win32Exception error)
        {
            if (error.NativeErrorCode == ErrorCancelled) return false;
            throw;
        }
    }

    // An elevated copy's default rights would lock a normal launch out of the single-instance mutex and the show-Home
    // event, so both name the user, administrators and SYSTEM explicitly.
    public static MutexSecurity SharedMutexSecurity()
    {
        var security = new MutexSecurity();
        foreach (SecurityIdentifier account in SharedWith())
            security.AddAccessRule(new MutexAccessRule(account, MutexRights.FullControl, AccessControlType.Allow));
        return security;
    }

    public static EventWaitHandleSecurity SharedEventSecurity()
    {
        var security = new EventWaitHandleSecurity();
        foreach (SecurityIdentifier account in SharedWith())
            security.AddAccessRule(new EventWaitHandleAccessRule(account, EventWaitHandleRights.FullControl, AccessControlType.Allow));
        return security;
    }

    static SecurityIdentifier[] SharedWith()
    {
        using (WindowsIdentity identity = WindowsIdentity.GetCurrent())
            return new[]
            {
                identity.User,
                new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null),
                new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null)
            };
    }
}
