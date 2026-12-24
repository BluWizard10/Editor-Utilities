#if UNITY_EDITOR_WIN && UNITY_6000_0_OR_NEWER
using System;
using System.Reflection;
using System.Runtime.InteropServices;
using UnityEditor;
using UnityEngine;

namespace BluWizard.Utilities
{
    [InitializeOnLoad]
    internal static class MouseWrapFix
    {
        // In points. After a wrap, Unity adds about a whole screen to the delta of every drag event.
        private const float MaxDragDelta = 500f;

        private const BindingFlags StaticFlags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags InstanceFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static readonly Type ViewType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GUIView");
        private static readonly PropertyInfo CurrentViewProperty = ViewType?.GetProperty("current", StaticFlags);
        private static readonly MethodInfo SendEventMethod = ViewType?.GetMethod("SendEvent", InstanceFlags, null, new[] { typeof(Event) }, null);
        private static readonly FieldInfo EventPtrField = typeof(Event).GetField("m_Ptr", InstanceFlags);

        private static Event _event;
        private static object _eventOwnPtr;
        private static Vector2 _lastMousePosition;

        [StructLayout(LayoutKind.Sequential)]
        private struct CursorPoint
        {
            public int X;
            public int Y;
        }

        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out CursorPoint point);

        [DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int index);

        [DllImport("user32.dll")]
        private static extern void mouse_event(uint flags, int x, int y, uint data, UIntPtr extraInfo);

        static MouseWrapFix()
        {
            // If Unity renames these internals, quietly do nothing.
            if (CurrentViewProperty == null || SendEventMethod == null) return;
            if (!TryHookGUIView()) TryHookGUIUtility();
        }

        // Unity 6000.5 and newer: every window is sent this one shared Event, right after beforeEventProcessed.
        private static bool TryHookGUIView()
        {
            var callbackField = ViewType.GetField("beforeEventProcessed", StaticFlags);
            if (callbackField?.FieldType != typeof(Action<EventType, KeyCode, EventModifiers>)) return false;

            _event = ViewType.GetField("m_Event", StaticFlags)?.GetValue(null) as Event;
            if (_event == null) return false;

            Action<EventType, KeyCode, EventModifiers> filter = (type, key, modifiers) => FilterSharedEvent();
            callbackField.SetValue(null, Delegate.Combine(filter, (Delegate)callbackField.GetValue(null)));
            return true;
        }

        // Unity 6000.0 to 6000.4: windows copy the native event themselves.
        private static void TryHookGUIUtility()
        {
            var callbackField = typeof(GUIUtility).GetField("processEvent", StaticFlags);
            if (callbackField == null || EventPtrField == null) return;

            // The first argument is an int or an EntityId, depending on the version.
            var args = callbackField.FieldType.GetGenericArguments();
            if (args.Length != 3 || args[1] != typeof(IntPtr) || args[2] != typeof(bool)) return;

            _event = new Event();
            _eventOwnPtr = EventPtrField.GetValue(_event);

            var filter = typeof(MouseWrapFix).GetMethod(nameof(FilterNativeEvent), StaticFlags).MakeGenericMethod(args[0]).CreateDelegate(callbackField.FieldType);
            callbackField.SetValue(null, Delegate.Combine(filter, (Delegate)callbackField.GetValue(null)));
        }

        private static void FilterSharedEvent()
        {
            var replacement = GetReplacement(_event);
            if (replacement == null) return;

            SendToCurrentView(replacement);
            _event.type = EventType.Used;
        }

        private static bool FilterNativeEvent<T>(T viewId, IntPtr nativeEvent)
        {
            if (nativeEvent == IntPtr.Zero) return false;

            Event replacement;
            EventPtrField.SetValue(_event, nativeEvent);
            try
            {
                replacement = GetReplacement(_event);
                if (replacement != null) _event.type = EventType.Used;
            }
            finally
            {
                // Event frees whatever it points to when it's collected, so it can't keep Unity's pointer.
                EventPtrField.SetValue(_event, _eventOwnPtr);
            }

            if (replacement == null) return false;

            SendToCurrentView(replacement);
            return true;
        }

        // IMGUI remembers the delta an event started with, so editing the event isn't enough. A corrected one has to be sent in its place.
        private static void SendToCurrentView(Event e) => SendEventMethod.Invoke(CurrentViewProperty.GetValue(null), new object[] { e });

        private static Event GetReplacement(Event e)
        {
            if (e.rawType != EventType.MouseDrag) return null;

            // mousePosition stays correct through a wrap, so the real movement can be read from it.
            var moved = e.mousePosition - _lastMousePosition;
            _lastMousePosition = e.mousePosition;

            if (!IsTooLarge(e.delta) || CurrentViewProperty.GetValue(null) == null) return null;

            ResendCursorPosition();
            return new Event(e) { delta = IsTooLarge(moved) ? Vector2.zero : moved };
        }

        private static bool IsTooLarge(Vector2 delta) => Mathf.Abs(delta.x) > MaxDragDelta || Mathf.Abs(delta.y) > MaxDragDelta;

        // Windows can keep reporting the old position after Unity wraps the cursor, for as long as the mouse keeps moving.
        // Sending the new position as mouse input usually shortens that.
        private static void ResendCursorPosition()
        {
            const int virtualScreenX = 76, virtualScreenY = 77, virtualScreenWidth = 78, virtualScreenHeight = 79;
            const uint move = 0x0001, virtualDesk = 0x4000, absolute = 0x8000;

            if (!GetCursorPos(out var cursor)) return;

            var x = ToAbsolute(cursor.X - GetSystemMetrics(virtualScreenX), GetSystemMetrics(virtualScreenWidth));
            var y = ToAbsolute(cursor.Y - GetSystemMetrics(virtualScreenY), GetSystemMetrics(virtualScreenHeight));
            mouse_event(move | virtualDesk | absolute, x, y, 0, UIntPtr.Zero);
        }

        // mouse_event takes positions from 0 to 65535 across all monitors, rounded up so they map back to the same pixel.
        private static int ToAbsolute(int pixel, int size) => (int)(((long)pixel * 65536 + size - 1) / size);
    }
}
#endif