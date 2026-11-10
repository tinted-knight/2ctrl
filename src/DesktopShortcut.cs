using System.Collections.Generic;

namespace TwoCtrl
{
    public sealed class MouseShortcut
    {
        private readonly HashSet<int> held = new HashSet<int>();
        private readonly HashSet<int> captured = new HashSet<int>();
        public void Seed(int button) { held.Add(button); }
        public DesktopAction Process(int button, bool down, bool injected, bool enabled, int selected)
        {
            if (injected || (button != 1 && button != 2)) return DesktopAction.Pass;
            bool repeat = held.Contains(button);
            if (down) held.Add(button); else held.Remove(button);
            if (captured.Contains(button))
            {
                if (!down) captured.Remove(button);
                return DesktopAction.Suppress;
            }
            if (!enabled || !down || repeat || button != selected) return DesktopAction.Pass;
            captured.Add(button);
            return DesktopAction.TaskView;
        }
    }

    public enum DesktopAction { Pass, Suppress, Left, Right, TaskView }

    // Physical state only; injected shortcuts must never be remapped recursively.
    public sealed class DesktopShortcut
    {
        private readonly HashSet<int> held = new HashSet<int>();
        private readonly HashSet<int> captured = new HashSet<int>();
        public void Seed(int key) { held.Add(key); }

        public DesktopAction Process(int key, bool down, bool injected, bool enabled)
        {
            if (injected) return DesktopAction.Pass;
            bool repeat = held.Contains(key);
            if (down) held.Add(key); else held.Remove(key);
            if (captured.Contains(key))
            {
                if (!down) captured.Remove(key);
                return DesktopAction.Suppress;
            }
            if (!enabled || !down || repeat || (key != 0x25 && key != 0x26 && key != 0x27)) return DesktopAction.Pass;
            if (!held.Contains(0x5B) && !held.Contains(0x5C)) return DesktopAction.Pass;
            for (int modifier = 0xA0; modifier <= 0xA5; modifier++)
                if (held.Contains(modifier)) return DesktopAction.Pass;
            captured.Add(key);
            if (key == 0x26) return DesktopAction.TaskView;
            return key == 0x25 ? DesktopAction.Left : DesktopAction.Right;
        }
    }
}
