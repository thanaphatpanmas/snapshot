using System.Collections.Generic;

// Code points in Segoe Fluent Icons (Windows 11) / Segoe MDL2 Assets (Windows 10), which share them.
static class Glyphs
{
    public const string Camera = "\uE722";
    public const string History = "\uE81C";
    public const string Settings = "\uE713";
    public const string Region = "\uEF20";
    public const string Window = "\uE737";
    public const string Screen = "\uE7F4";
    public const string Repeat = "\uE72C";
    public const string Ocr = "\uE8AC";
    public const string Record = "\uE7C8";
    public const string Video = "\uE714";
    public const string Picture = "\uE91B";
    public const string Folder = "\uE838";
    public const string Copy = "\uE8C8";
    public const string Save = "\uE74E";
    public const string SaveAs = "\uE792";
    public const string Undo = "\uE7A7";
    public const string Delete = "\uE74D";
    public const string Pen = "\uE70F";
    public const string Arrow = "\uE72A";
    public const string Rectangle = "\uE739";
    public const string Ellipse = "\uEA3A";
    public const string Text = "\uE8D2";
    public const string Pixelate = "\uE8B3";
    public const string Crop = "\uE7A8";
    public const string Palette = "\uE790";
    public const string ChevronDown = "\uE70D";
    public const string OpenExternal = "\uE8A7";
    public const string Info = "\uE946";
    public const string Sync = "\uE895";
    public const string Timer = "\uE916";
    public const string Close = "\uE711";
    public const string Mouse = "\uE962";
    public const string Stop = "\uE71A";
    public const string CheckMark = "\uE73E";
    public const string Globe = "\uE774";
    public const string Power = "\uE7E8";
    public const string Shield = "\uEA18";
    public const string Pointer = "\uE8B0";
    public const string Zoom = "\uE71E";
    public const string Volume = "\uE767";
    public const string Sliders = "\uE9E9";

    static readonly Dictionary<CaptureAction, string> ActionGlyphs = new Dictionary<CaptureAction, string>
    {
        { CaptureAction.Region, Region },
        { CaptureAction.Window, Window },
        { CaptureAction.FullScreen, Screen },
        { CaptureAction.RepeatLastRegion, Repeat },
        { CaptureAction.Ocr, Ocr },
        { CaptureAction.Record, Record }
    };

    public static string For(CaptureAction action)
    {
        return ActionGlyphs[action];
    }
}
