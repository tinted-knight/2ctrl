using System;
using TwoCtrl;
class TapDetectorTests
{
    static int count;
    static void Equal(int expected, int actual, string scenario)
    {
        count++;
        if (expected != actual) throw new Exception(scenario + ": expected " + expected + ", got " + actual);
    }
    static int Down(TapDetector d, int k) { return d.Process(k, true, false); }
    static int Up(TapDetector d, int k) { return d.Process(k, false, false); }
    static void Main()
    {
        int left = TapDetector.LeftControl, right = TapDetector.RightControl;
        var d = new TapDetector();
        Equal(0, Down(d, left), "switch only on release");
        Equal(left, Up(d, left), "left solo");
        Down(d, right); Equal(right, Up(d, right), "right solo");
        Down(d, left); Down(d, 67); Up(d, 67); Equal(0, Up(d, left), "Ctrl+C");
        Down(d, left); Down(d, 67); Equal(0, Up(d, left), "Ctrl released before C"); Up(d, 67);
        Down(d, 65); Down(d, left); Equal(0, Up(d, left), "key already held"); Up(d, 65);
        Down(d, left); Down(d, right); Equal(0, Up(d, right), "both controls"); Equal(0, Up(d, left), "both released");
        Down(d, left); d.Cancel(); Equal(0, Up(d, left), "mouse or pause cancels");
        Down(d, left); Down(d, left); Equal(left, Up(d, left), "repeat produces one switch"); Equal(0, Up(d, left), "duplicate release");
        Down(d, right); d.Process(65, true, true); Equal(0, Up(d, right), "injected event cancels");
        d.Process(left, true, true); Down(d, 0xA5); Up(d, 0xA5); Equal(0, d.Process(left, false, true), "AltGr synthetic Ctrl");
        Down(d, left); Down(d, 0xA5); Up(d, 0xA5); Equal(0, Up(d, left), "AltGr reported as physical Ctrl");
        d.Seed(left); Equal(0, Up(d, left), "Ctrl held at startup");
        Down(d, left); Equal(left, Up(d, left), "fresh tap after cancellation");
        DesktopShortcuts();
        MouseShortcuts();
        Console.WriteLine("Passed " + count + " assertions.");
    }
    static void Action(DesktopAction expected, DesktopShortcut d, int key, bool down, string scenario, bool injected = false, bool enabled = true)
    {
        Equal((int)expected, (int)d.Process(key, down, injected, enabled), scenario);
    }
    static void MouseShortcuts()
    {
        foreach (int button in new[] { 1, 2 })
        {
            var d = new MouseShortcut();
            Equal((int)DesktopAction.Pass, (int)d.Process(button, true, false, true, 0), "mouse disabled by default");
            Equal((int)DesktopAction.Pass, (int)d.Process(button, false, false, true, 0), "disabled release");
            Equal((int)DesktopAction.Pass, (int)d.Process(button, true, true, true, button), "injected click passes");
            Equal((int)DesktopAction.TaskView, (int)d.Process(button, true, false, true, button), "selected mouse button");
            Equal((int)DesktopAction.Suppress, (int)d.Process(button, true, false, true, button), "one trigger per press");
            Equal((int)DesktopAction.Pass, (int)d.Process(button, false, true, true, button), "injected release preserves capture");
            Equal((int)DesktopAction.Suppress, (int)d.Process(button, false, false, false, 0), "captured release survives pause or reassignment");
            Equal((int)DesktopAction.Pass, (int)d.Process(button, true, false, false, button), "pause or modifiers disable remap");
            Equal((int)DesktopAction.Pass, (int)d.Process(button, true, false, true, button), "resume does not capture held button");
            d.Process(button, false, false, true, button);
            Equal((int)DesktopAction.Pass, (int)d.Process(3 - button, true, false, true, button), "other side button unchanged");
            Equal((int)DesktopAction.TaskView, (int)d.Process(button, true, false, true, button), "selected works independently");
            var seeded = new MouseShortcut();
            seeded.Seed(button);
            Equal((int)DesktopAction.Pass, (int)seeded.Process(button, false, false, true, button), "button held at startup");
            Equal((int)DesktopAction.TaskView, (int)seeded.Process(button, true, false, true, button), "fresh click after startup");
        }
    }
    static void DesktopShortcuts()
    {
        foreach (int win in new[] { 0x5B, 0x5C })
        foreach (int arrow in new[] { 0x25, 0x26, 0x27 })
        {
            var d = new DesktopShortcut();
            Action(DesktopAction.Pass, d, win, true, "Win passes through");
            Action(arrow == 0x26 ? DesktopAction.TaskView : arrow == 0x25 ? DesktopAction.Left : DesktopAction.Right, d, arrow, true, "Win+arrow switches");
            Action(DesktopAction.Pass, d, arrow, true, "injected arrow passes through", true);
            Action(DesktopAction.Pass, d, arrow, false, "injected release preserves capture", true);
            Action(DesktopAction.Suppress, d, arrow, true, "hold switches once");
            Action(DesktopAction.Pass, d, win, false, "Win release passes through");
            Action(DesktopAction.Suppress, d, arrow, false, "arrow release captured even after pause", false, false);
            Action(DesktopAction.Pass, d, arrow, true, "ordinary arrow after capture");
            Action(DesktopAction.Pass, d, arrow, false, "ordinary release");
        }
        foreach (int modifier in new[] { 0xA0, 0xA1, 0xA2, 0xA3, 0xA4, 0xA5 })
        foreach (int arrow in new[] { 0x25, 0x26, 0x27 })
        {
            var d = new DesktopShortcut();
            d.Seed(0x5B); d.Seed(modifier);
            Action(DesktopAction.Pass, d, arrow, true, "extra modifier preserves shortcut");
            Action(DesktopAction.Pass, d, modifier, false, "modifier release");
            Action(DesktopAction.Pass, d, arrow, true, "do not capture midway through hold");
            Action(DesktopAction.Pass, d, arrow, false, "uncaptured release");
            Action(arrow == 0x26 ? DesktopAction.TaskView : arrow == 0x25 ? DesktopAction.Left : DesktopAction.Right, d, arrow, true, "fresh press after modifier release");
        }
        var paused = new DesktopShortcut();
        paused.Seed(0x5C);
        Action(DesktopAction.Pass, paused, 0x25, true, "pause disables remapping", false, false);
        Action(DesktopAction.Pass, paused, 0x25, true, "resume does not capture held arrow");
        Action(DesktopAction.Pass, paused, 0x25, false, "paused press release");
        Action(DesktopAction.Left, paused, 0x25, true, "resume remaps fresh press");
    }
}
