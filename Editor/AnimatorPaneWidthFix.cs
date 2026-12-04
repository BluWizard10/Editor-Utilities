using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

// Script Designed by BluWizard LABS. https://bluwizard.net

namespace BluWizard.Utilities
{
    // Forces the Animator window remember the width of the Layers/Parameters panel, which broke in Unity 6 due to it's rebuilt backend.
    // This is done by giving the split view a viewDataKey and saves the width value per-project under Library/UIElements/EditorWindows.
    //
    // Because this fix aimed at Unity 6, this script will do nothing in Unity 2022 or older.
    [InitializeOnLoad]
    internal static class AnimatorPaneWidthFix
    {
        private const string SplitViewDataKey = "BluWizard.AnimatorPaneWidthFix.MainLayout";

        // After a domain reload or editor startup, look for Animator windows a few times in case they're restored late.
        private const int StartupScanCount = 6;
        private const double StartupScanInterval = 0.5;

        private static readonly Type AnimatorWindowType = Type.GetType("UnityEditor.Graphs.AnimatorControllerTool, UnityEditor.Graphs");

        private static readonly FieldInfo MainLayoutField = AnimatorWindowType?.GetField("m_MainLayout", BindingFlags.Instance | BindingFlags.NonPublic);

        private static int _startupScansLeft = StartupScanCount;
        private static double _nextStartupScanTime;
        private static EditorWindow _lastFocusedWindow;
        private static EditorWindow _lastMouseOverWindow;

        static AnimatorPaneWidthFix()
        {
            // If Unity renames these internals, quietly do nothing rather than throw on every update.
            if (MainLayoutField == null) return;

            EditorApplication.update += OnUpdate;
        }

        private static void OnUpdate()
        {
            var focused = EditorWindow.focusedWindow;
            if (focused != _lastFocusedWindow)
            {
                _lastFocusedWindow = focused;
                TryApply(focused);
            }

            var mouseOver = EditorWindow.mouseOverWindow;
            if (mouseOver != _lastMouseOverWindow)
            {
                _lastMouseOverWindow = mouseOver;
                TryApply(mouseOver);
            }

            if (_startupScansLeft > 0 && EditorApplication.timeSinceStartup >= _nextStartupScanTime)
            {
                _startupScansLeft--;
                _nextStartupScanTime = EditorApplication.timeSinceStartup + StartupScanInterval;

                foreach (var window in Resources.FindObjectsOfTypeAll(AnimatorWindowType))
                {
                    TryApply(window as EditorWindow);
                }
            }
        }

        private static void TryApply(EditorWindow window)
        {
            if (window == null || !AnimatorWindowType.IsInstanceOfType(window)) return;

            if (!(MainLayoutField.GetValue(window) is TwoPaneSplitView splitView)) return;

            if (!string.IsNullOrEmpty(splitView.viewDataKey)) return;

            splitView.viewDataKey = SplitViewDataKey;
        }
    }
}
