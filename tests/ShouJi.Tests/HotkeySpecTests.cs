using System;
using ShouJi.Core;

namespace ShouJi.Tests
{
    internal static class HotkeySpecTests
    {
        private static void AssertTrue(bool condition, string message)
        {
            if (!condition)
                throw new Exception(message ?? "assertion failed");
        }

        private static void AssertEqual<T>(T expected, T actual, string message)
        {
            if (!Equals(expected, actual))
                throw new Exception((message ?? "values differ") + " expected=[" + expected + "] actual=[" + actual + "]");
        }

        public static void ParseCtrlP()
        {
            HotkeySpec spec = HotkeySpecs.Parse("Ctrl+P");
            AssertTrue(spec != null, "Ctrl+P parses");
            AssertEqual("Ctrl+P", spec.Name, "canonical name");
            AssertEqual("Ctrl + P", spec.DisplayName, "display name");
            AssertEqual(HotkeySpecs.ModControl, spec.Modifiers, "modifiers");
            AssertEqual((uint)0x50, spec.VirtualKey, "virtual key");
        }

        public static void ParseAcceptsCaseAndOrder()
        {
            HotkeySpec spec = HotkeySpecs.Parse("shift+CTRL+p");
            AssertTrue(spec != null, "mixed case parses");
            AssertEqual("Ctrl+Shift+P", spec.Name, "modifiers are emitted in canonical order");
            AssertEqual("Ctrl + Shift + P", spec.DisplayName, "display");
            AssertEqual(HotkeySpecs.ModControl | HotkeySpecs.ModShift, spec.Modifiers, "modifiers");
            AssertEqual((uint)0x50, spec.VirtualKey, "virtual key");

            HotkeySpec all = HotkeySpecs.Parse("win+alt+shift+control+F12");
            AssertTrue(all != null, "all modifiers parse");
            AssertEqual("Ctrl+Alt+Shift+Win+F12", all.Name, "all modifier canonical order");
            AssertEqual("Ctrl + Alt + Shift + Win + F12", all.DisplayName, "all modifier display");
            AssertEqual(HotkeySpecs.ModControl | HotkeySpecs.ModAlt | HotkeySpecs.ModShift | HotkeySpecs.ModWin, all.Modifiers, "all modifier bits");
            AssertEqual((uint)0x7B, all.VirtualKey, "F12 virtual key");
        }

        public static void ParseSpaceKeepsDisplay()
        {
            HotkeySpec spec = HotkeySpecs.Parse("Ctrl+Shift+Space");
            AssertTrue(spec != null, "Ctrl+Shift+Space parses");
            AssertEqual("Ctrl+Shift+Space", spec.Name, "preset canonical name");
            AssertEqual("Ctrl + Shift + 空格", spec.DisplayName, "space keeps Chinese display");
            AssertEqual((uint)0x20, spec.VirtualKey, "space vk");
            AssertTrue(HotkeySpecs.Parse("Ctrl+空格") != null, "Chinese space token accepted");
        }

        public static void ParseRejectsInvalidCombinations()
        {
            AssertTrue(HotkeySpecs.Parse(null) == null, "null rejected");
            AssertTrue(HotkeySpecs.Parse("") == null, "empty rejected");
            AssertTrue(HotkeySpecs.Parse("   ") == null, "blank rejected");
            AssertTrue(HotkeySpecs.Parse("P") == null, "no modifier rejected");
            AssertTrue(HotkeySpecs.Parse("Ctrl") == null, "no key rejected");
            AssertTrue(HotkeySpecs.Parse("Ctrl+Alt") == null, "modifiers only rejected");
            AssertTrue(HotkeySpecs.Parse("Ctrl+P+Q") == null, "two keys rejected");
            AssertTrue(HotkeySpecs.Parse("Ctrl+NotAKey") == null, "unknown key rejected");
            AssertTrue(HotkeySpecs.Parse("Ctrl++P") == null, "empty token rejected");
            AssertTrue(HotkeySpecs.Parse("F25") == null, "F25 rejected");
            AssertTrue(HotkeySpecs.Parse("Ctrl+F25") == null, "Ctrl+F25 rejected");
            AssertTrue(HotkeySpecs.Parse("Shift+1") != null, "digit key accepted");
            AssertTrue(HotkeySpecs.Parse("Alt+Tab") != null, "named key accepted");
        }

        public static void CreateFromRecordedKeys()
        {
            HotkeySpec spec = HotkeySpecs.Create(true, false, false, false, 0x50);
            AssertTrue(spec != null, "Create Ctrl+P");
            AssertEqual("Ctrl+P", spec.Name, "created name");
            AssertEqual("Ctrl + P", spec.DisplayName, "created display");

            HotkeySpec again = HotkeySpecs.Parse(spec.Name);
            AssertTrue(again != null, "created name reparses");
            AssertEqual(spec.VirtualKey, again.VirtualKey, "roundtrip key");
            AssertEqual(spec.Modifiers, again.Modifiers, "roundtrip modifiers");

            AssertTrue(HotkeySpecs.Create(false, false, false, false, 0x50) == null, "no modifier rejected");
            AssertTrue(HotkeySpecs.Create(true, false, false, false, 0x12) == null, "modifier key rejected as main key");
            AssertTrue(HotkeySpecs.Create(true, false, false, false, 0x1B) == null, "Escape not supported");
            AssertTrue(HotkeySpecs.IsSupportedKey(0x41), "letter supported");
            AssertTrue(HotkeySpecs.IsSupportedKey(0x70), "F1 supported");
            AssertTrue(HotkeySpecs.IsSupportedKey(0x87), "F24 supported");
            AssertTrue(!HotkeySpecs.IsSupportedKey(0x88), "F25 not supported");

            HotkeySpec digits = HotkeySpecs.Create(true, true, false, false, 0x31);
            AssertEqual("Ctrl+Alt+1", digits.Name, "digit canonical name");
        }
    }
}
