// What the Home window needs from the running app (implemented by the tray context, which owns settings, hotkeys and captures).
interface IHomeHost
{
    AppSettings Settings { get; }
    bool IsRecording { get; }
    void CaptureFromHome(CaptureAction action);
    void ApplySettings(AppSettings settings);
    void SetHotkeyEditing(bool isEditing);
    bool SetRunAsAdministrator(bool enabled);
    void CheckForUpdates();
    void OpenSaveFolder();
}
