using System;
using System.Windows.Automation;

namespace BrowserTabs
{
    /// <summary>
    /// Represents a single browser tab in a Chromium-based browser.
    /// </summary>
    public class BrowserTab
    {
        /// <summary>
        /// Unique identifier for the tab.
        /// </summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// The title of the tab.
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// The UI Automation element representing the tab.
        /// </summary>
        public AutomationElement? AutomationElement { get; set; }

        /// <summary>
        /// The MSAA accessible object representing the tab (used for Opera GX and sandboxed Chromium).
        /// </summary>
        public Accessibility.IAccessible? AccessibleObject { get; set; }

        /// <summary>
        /// The MSAA Child ID.
        /// </summary>
        public int ChildId { get; set; }

        /// <summary>
        /// The window handle for restoring the window before activating the tab.
        /// </summary>
        public IntPtr Hwnd { get; set; }

        /// <summary>
        /// Is the tab part of a minimized window.
        /// </summary>
        public bool IsMinimized { get; set; }

        /// <summary>
        /// The name of the browser process that owns this tab.
        /// </summary>
        public string BrowserName { get; set; } = string.Empty;

        /// <summary>
        /// Activates this browser tab.
        /// </summary>
        /// <returns>True if successful, false otherwise.</returns>
        public bool ActivateTab()
        {
            try
            {
                if (IsMinimized && Hwnd != IntPtr.Zero)
                    NativeMethods.ShowWindow(Hwnd, NativeMethods.SW_RESTORE);

                if (Hwnd != IntPtr.Zero)
                    NativeMethods.SetForegroundWindow(Hwnd);

                // MSAA (Opera GX and sandboxed Chromium)
                if (AccessibleObject != null)
                {
                    try
                    {
                        AccessibleObject.accSelect(NativeMethods.SELFLAG_TAKEFOCUS | NativeMethods.SELFLAG_TAKESELECTION, ChildId);
                    }
                    catch { }

                    try
                    {
                        AccessibleObject.accDoDefaultAction(ChildId);
                    }
                    catch { }

                    return true;
                }

                // Chromium / Opera (UIA SelectionItemPattern)
                if (AutomationElement != null && AutomationElement.TryGetCurrentPattern(SelectionItemPattern.Pattern, out var pattern) && pattern is SelectionItemPattern selectionPattern)
                {
                    selectionPattern.Select();
                    return true;
                }
                
                // Firefox / InvokePattern
                if (AutomationElement != null && AutomationElement.TryGetCurrentPattern(InvokePattern.Pattern, out var invokePattern) && invokePattern is InvokePattern invoke)
                {
                    invoke.Invoke();
                    return true;
                }

                // Fallback focus
                if (AutomationElement != null)
                {
                    AutomationElement.SetFocus();
                    return true;
                }
            }
            catch (ElementNotAvailableException ex)
            {
                Console.Error.WriteLine($"Element not available: {ex}");
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error activating tab: {ex}");
            }

            return false;
        }

        /// <summary>
        /// Closes this browser tab.
        /// </summary>
        /// <returns>True if successful, false otherwise.</returns>
        public bool CloseTab()
        {
            try
            {
                // MSAA CloseTab
                if (AccessibleObject != null)
                {
                    int childCount = AccessibleObject.accChildCount;
                    if (childCount > 0)
                    {
                        object[] children = new object[childCount];
                        if (NativeMethods.AccessibleChildren(AccessibleObject, 0, childCount, children, out int obtained) == 0)
                        {
                            for (int i = 0; i < obtained; i++)
                            {
                                if (children[i] is Accessibility.IAccessible childAcc)
                                {
                                    try
                                    {
                                        childAcc.accDoDefaultAction(0);
                                        return true;
                                    }
                                    catch { }
                                }
                            }
                        }
                    }

                    try
                    {
                        AccessibleObject.accDoDefaultAction(ChildId);
                        return true;
                    }
                    catch { }
                }

                if (AutomationElement is null)
                {
                    Console.Error.WriteLine("Cannot close tab because AutomationElement and AccessibleObject are null");
                    return false;
                }

                // Special handling for closing Microsoft Edge tab- needs to be activated first
                if (BrowserName.Equals("msedge", StringComparison.OrdinalIgnoreCase))
                    ActivateTab();

                var closeButtons = AutomationElement.FindAll(
                    TreeScope.Children,
                    new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button)
                );

                if (closeButtons.Count > 0)
                {
                    AutomationElement? targetButton = null;
                    foreach (AutomationElement btn in closeButtons)
                    {
                        var name = btn.GetCurrentPropertyValue(AutomationElement.NameProperty) as string;
                        if (string.IsNullOrEmpty(name) || name.IndexOf("close", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            targetButton = btn;
                            break;
                        }
                    }
                    targetButton ??= closeButtons[0];

                    if (targetButton.TryGetCurrentPattern(InvokePattern.Pattern, out var invokePatternObj) && invokePatternObj is InvokePattern invokePattern)
                    {
                        invokePattern.Invoke();
                        return true;
                    }
                }
            }
            catch (ElementNotAvailableException ex)
            {
                Console.Error.WriteLine($"Element not available: {ex}");
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error closing tab: {ex}");
            }

            return false;
        }
    }
}
