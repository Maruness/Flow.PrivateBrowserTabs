using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Automation;
using System.Runtime.InteropServices;

namespace BrowserTabs
{
    /// <summary>
    /// Retrieve, activate, and close tabs in Chromium-based browsers.
    /// </summary>
    public class BrowserTabManager
    {
        private const string ChromiumName = "chromium";

        private const string FirefoxName = "firefox";

        private static readonly HashSet<string> ChromiumProcessNames = new(
            new[] { "msedge", "chrome", "brave", "vivaldi", "opera", "operagx", "opera_gx", ChromiumName },
            StringComparer.OrdinalIgnoreCase);

        private static readonly HashSet<string> FirefoxProcessNames = new(
            new[] { FirefoxName },
            StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Retrieves open tabs from all Chromium-based and Firefox-based browser windows,
        /// </summary>
        /// <param name="cancellationToken">Token to cancel the operation.</param>
        /// <returns>List of BrowserTab objects representing each open tab.</returns>
        public static List<BrowserTab> GetAllTabs(CancellationToken cancellationToken = default)
        {
            var tabBag = new ConcurrentBag<BrowserTab>();

            try
            {
                if (cancellationToken.IsCancellationRequested)
                    return new List<BrowserTab>();

                var browserWindows = GetAllBrowserWindows(cancellationToken);

                if (cancellationToken.IsCancellationRequested)
                    return new List<BrowserTab>();

                Parallel.ForEach(
                    browserWindows,
                    new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount, CancellationToken = cancellationToken },
                    window =>
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        try
                        {
                            var process = Process.GetProcessById(window.processId);
                            AutomationElement? mainWindow = null;
                            try
                            {
                                mainWindow = AutomationElement.FromHandle(window.hwnd);
                            }
                            catch { }

                            var tabs = new List<BrowserTab>();
                            if (window.browserTypeName == ChromiumName)
                            {
                                tabs = !IsWindowMinimized(window.hwnd)
                                        ? GetTabsFromWindow(mainWindow, process, window.hwnd, cancellationToken)
                                        : (mainWindow != null ? GetTabsFromWindowMinimized(mainWindow, process, window.hwnd, cancellationToken) : new List<BrowserTab>());
                            }
                            else if (window.browserTypeName == FirefoxName && mainWindow != null)
                            {
                                tabs = GetFirefoxTabsFromWindow(mainWindow, process, window.hwnd, cancellationToken);
                            }

                            for (int i = 0; i < tabs.Count; i++)
                            {
                                cancellationToken.ThrowIfCancellationRequested();

                                tabBag.Add(tabs[i]);
                            }
                        }
                        catch (ArgumentException)
                        {
                            // Process might have exited, ignore
                        }
                    });
            }
            catch (OperationCanceledException)
            {
                return new List<BrowserTab>();
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error getting Chromium tabs: {ex}");
            }

            return new List<BrowserTab>(tabBag);
        }

        /// <summary>
        /// Retrieves open tabs from all Chromium-based browser windows,
        /// using a unified logic to avoid duplicate or separate calls.
        /// </summary>
        /// <param name="cancellationToken">Token to cancel the operation.</param>
        /// <returns>List of BrowserTab objects representing each open tab.</returns>
        public static List<BrowserTab> GetAllChromiumTabs(CancellationToken cancellationToken = default)
        {
            var tabBag = new ConcurrentBag<BrowserTab>();

            try
            {
                if (cancellationToken.IsCancellationRequested)
                    return new List<BrowserTab>();

                var browserWindows = GetAllChromiumWindows(cancellationToken);

                if (cancellationToken.IsCancellationRequested)
                    return new List<BrowserTab>();

                Parallel.ForEach(
                    browserWindows,
                    new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount, CancellationToken = cancellationToken },
                    window =>
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        try
                        {
                            var process = Process.GetProcessById(window.processId);
                            AutomationElement? mainWindow = null;
                            try
                            {
                                mainWindow = AutomationElement.FromHandle(window.hwnd);
                            }
                            catch { }

                            var tabs = !IsWindowMinimized(window.hwnd)
                                ? GetTabsFromWindow(mainWindow, process, window.hwnd, cancellationToken)
                                : (mainWindow != null ? GetTabsFromWindowMinimized(mainWindow, process, window.hwnd, cancellationToken) : new List<BrowserTab>());

                            for (int i = 0; i < tabs.Count; i++)
                            {
                                cancellationToken.ThrowIfCancellationRequested();

                                tabBag.Add(tabs[i]);
                            }
                        }
                        catch (ArgumentException)
                        {
                            // Process might have exited, ignore
                        }
                    });
            }
            catch (OperationCanceledException)
            {
                return new List<BrowserTab>();
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error getting Chromium tabs: {ex}");
            }

            return new List<BrowserTab>(tabBag);
        }

        /// <summary>
        /// Retrieves open tabs from all Firefox-based browser windows,
        /// using a unified logic to avoid duplicate or separate calls.
        /// </summary>
        /// <param name="cancellationToken">Token to cancel the operation.</param>
        /// <returns>List of BrowserTab objects representing each open tab.</returns>
        public static List<BrowserTab> GetAllFirefoxTabs(CancellationToken cancellationToken = default)
        {
            var tabBag = new ConcurrentBag<BrowserTab>();

            try
            {
                if (cancellationToken.IsCancellationRequested)
                    return new List<BrowserTab>();

                var browserWindows = GetAllFirefoxWindows(cancellationToken);

                if (cancellationToken.IsCancellationRequested)
                    return new List<BrowserTab>();

                Parallel.ForEach(
                    browserWindows,
                    new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount, CancellationToken = cancellationToken },
                    window =>
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        try
                        {
                            var process = Process.GetProcessById(window.processId);
                            var mainWindow = AutomationElement.FromHandle(window.hwnd);
                            if (mainWindow is null)
                                return;

                            var tabs = GetFirefoxTabsFromWindow(mainWindow, process, window.hwnd, cancellationToken);

                            for (int i = 0; i < tabs.Count; i++)
                            {
                                cancellationToken.ThrowIfCancellationRequested();

                                tabBag.Add(tabs[i]);
                            }
                        }
                        catch (ArgumentException)
                        {
                            // Process might have exited, ignore
                        }
                    });
            }
            catch (OperationCanceledException)
            {
                return new List<BrowserTab>();
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error getting Firefox tabs: {ex}");
            }

            return new List<BrowserTab>(tabBag);
        }


        /// <summary>
        /// Retrieves all tabs from a specific browser window.
        /// </summary>
        /// <param name="mainWindow">AutomationElement representing the browser window.</param>
        /// <param name="process">Process object for the browser.</param>
        /// <param name="hwnd">The window handle for restoring/focusing the window.</param>
        /// <param name="cancellationToken">Token to cancel the operation.</param>
        /// <returns>List of BrowserTab objects found in the window.</returns>
        private static List<BrowserTab> GetTabsFromWindow(AutomationElement? mainWindow, Process process, IntPtr hwnd, CancellationToken cancellationToken)
        {
            var tabs = new List<BrowserTab>();
            try
            {
                if (cancellationToken.IsCancellationRequested)
                    return new List<BrowserTab>();

                if (mainWindow != null)
                {
                    var tabCondition =
                        new OrCondition(
                            new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.TabItem),
                            new PropertyCondition(AutomationElement.ClassNameProperty, "EdgeTab"), // Microsoft Edge
                            new PropertyCondition(AutomationElement.ClassNameProperty, "Tab") // Chrome, Brave, Vivaldi, Opera, Chromium
                    );

                    AutomationElementCollection tabElements = mainWindow.FindAll(TreeScope.Descendants, tabCondition);

                    int count = tabElements.Count;
                    if (count > 0)
                    {
                        if (cancellationToken.IsCancellationRequested)
                            return new List<BrowserTab>();

                        // Use partitioner for better parallelism
                        var rangePartitioner = Partitioner.Create(0, count);
                        var tabList = new BrowserTab[count];

                        Parallel.ForEach(rangePartitioner, new ParallelOptions { CancellationToken = cancellationToken }, range =>
                        {
                            cancellationToken.ThrowIfCancellationRequested();

                            for (int i = range.Item1; i < range.Item2; i++)
                            {
                                cancellationToken.ThrowIfCancellationRequested();

                                var tabElement = tabElements[i];
                                var tab = CreateTabFromElement(tabElement, process, i, hwnd);
                                if (tab != null)
                                    tabList[i] = tab;
                            }
                        });

                        // Add non-null tabs to result
                        for (int i = 0; i < count; i++)
                        {
                            cancellationToken.ThrowIfCancellationRequested();

                            if (tabList[i] != null)
                                tabs.Add(tabList[i]);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"UIA Error getting tabs from window: {ex}");
            }

            // Fallback to MSAA (IAccessible) for Opera GX and sandboxed Chromium windows
            if (tabs.Count == 0 && hwnd != IntPtr.Zero)
            {
                try
                {
                    var msaaTabs = GetTabsFromWindowMsaa(hwnd, process, cancellationToken);
                    if (msaaTabs.Count > 0)
                        return msaaTabs;
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine($"MSAA Error getting tabs from window: {ex}");
                }
            }

            return tabs;
        }

        /// <summary>
        /// Retrieves tabs from a browser window using Microsoft Active Accessibility (MSAA).
        /// </summary>
        private static List<BrowserTab> GetTabsFromWindowMsaa(IntPtr hwnd, Process process, CancellationToken cancellationToken)
        {
            var tabs = new List<BrowserTab>();
            if (cancellationToken.IsCancellationRequested)
                return tabs;

            Accessibility.IAccessible acc;
            Guid riid = NativeMethods.IID_IAccessible;
            int hr = NativeMethods.AccessibleObjectFromWindow(hwnd, NativeMethods.OBJID_CLIENT, ref riid, out acc);
            if (hr == 0 && acc != null)
            {
                FindMsaaTabsRecursive(acc, hwnd, process, tabs, 0, cancellationToken);
            }

            return tabs;
        }

        private static void FindMsaaTabsRecursive(Accessibility.IAccessible acc, IntPtr hwnd, Process process, List<BrowserTab> result, int depth, CancellationToken cancellationToken)
        {
            if (depth > 15 || cancellationToken.IsCancellationRequested)
                return;

            try
            {
                int childCount = acc.accChildCount;
                if (childCount == 0)
                    return;

                object[] children = new object[childCount];
                if (NativeMethods.AccessibleChildren(acc, 0, childCount, children, out int obtained) == 0)
                {
                    for (int i = 0; i < obtained; i++)
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        object child = children[i];
                        if (child is Accessibility.IAccessible childAcc)
                        {
                            object? roleObj = null;
                            try { roleObj = childAcc.get_accRole(0); } catch { }

                            if (roleObj is int role && role == NativeMethods.ROLE_SYSTEM_PAGETAB)
                            {
                                string name = "";
                                try { name = childAcc.get_accName(0) ?? ""; } catch { }

                                if (!string.IsNullOrEmpty(name) &&
                                    !name.Equals("New Tab", StringComparison.OrdinalIgnoreCase) &&
                                    !name.Equals("Search tabs", StringComparison.OrdinalIgnoreCase) &&
                                    name.IndexOf("about:blank", StringComparison.OrdinalIgnoreCase) < 0)
                                {
                                    result.Add(new BrowserTab
                                    {
                                        Id = $"{process.Id}_{result.Count}",
                                        Title = name,
                                        IsMinimized = false,
                                        AccessibleObject = childAcc,
                                        ChildId = 0,
                                        Hwnd = hwnd,
                                        BrowserName = process.ProcessName
                                    });
                                }
                            }
                            else
                            {
                                FindMsaaTabsRecursive(childAcc, hwnd, process, result, depth + 1, cancellationToken);
                            }
                        }
                        else if (child is int childId)
                        {
                            object? roleObj = null;
                            try { roleObj = acc.get_accRole(childId); } catch { }

                            if (roleObj is int role && role == NativeMethods.ROLE_SYSTEM_PAGETAB)
                            {
                                string name = "";
                                try { name = acc.get_accName(childId) ?? ""; } catch { }

                                if (!string.IsNullOrEmpty(name) &&
                                    !name.Equals("New Tab", StringComparison.OrdinalIgnoreCase) &&
                                    !name.Equals("Search tabs", StringComparison.OrdinalIgnoreCase) &&
                                    name.IndexOf("about:blank", StringComparison.OrdinalIgnoreCase) < 0)
                                {
                                    result.Add(new BrowserTab
                                    {
                                        Id = $"{process.Id}_{result.Count}",
                                        Title = name,
                                        IsMinimized = false,
                                        AccessibleObject = acc,
                                        ChildId = childId,
                                        Hwnd = hwnd,
                                        BrowserName = process.ProcessName
                                    });
                                }
                            }
                        }
                    }
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch
            {
                // Ignore COM errors during traversal
            }
        }

        /// <summary>
        /// Retrieves all tabs from Firefox browser window.
        /// </summary>
        /// <param name="mainWindow">AutomationElement representing the browser window.</param>
        /// <param name="process">Process object for the browser.</param>
        /// <param name="hwnd">The window handle for restoring/focusing the window.</param>
        /// <param name="cancellationToken">Token to cancel the operation.</param>
        /// <returns>List of BrowserTab objects found in the window.</returns>
        private static List<BrowserTab> GetFirefoxTabsFromWindow(AutomationElement mainWindow, Process process, IntPtr hwnd, CancellationToken cancellationToken)
        {
            var tabs = new List<BrowserTab>();
            try
            {
                if (cancellationToken.IsCancellationRequested)
                    return new List<BrowserTab>();

                // Firefox: In both horizontal and vertical tabs, Tab element with TabItem elements is always
                // the first Tab element, so we can find it and then look through its children.
                var tabElement = mainWindow.FindFirst(TreeScope.Descendants,
                    new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Tab));

                if (tabElement == null)
                    return tabs;

                if (cancellationToken.IsCancellationRequested)
                    return new List<BrowserTab>();

                var tabItems = tabElement.FindAll(TreeScope.Children, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.TabItem));

                for (int i = 0; i < tabItems.Count; i++)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    var tab = CreateTabFromElement(tabItems[i], process, i, hwnd);
                    if (tab != null)
                        tabs.Add(tab);
                }
            }
            catch (ElementNotAvailableException ex)
            {
                Console.Error.WriteLine($"Element not available: {ex}");
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error getting tabs from window: {ex}");
            }

            return tabs;
        }

        /// <summary>
        /// Retrieves all tabs from a minimized browser window, specifically handling Edge's minimized tabs.
        /// This is currently unable to retrieve tabs from minimized windows in Chrome, and possibly other browsers like Brave, etc.
        /// </summary>
        /// <param name="mainWindow">AutomationElement representing the browser window.</param>
        /// <param name="process">Process object for the browser.</param>
        /// <param name="hwnd">The window handle for restoring the window before activating the tab.</param>
        /// <param name="cancellationToken">Token to cancel the operation.</param>
        /// <returns>List of BrowserTab objects found in the minimized window.</returns>
        private static List<BrowserTab> GetTabsFromWindowMinimized(AutomationElement mainWindow, Process process, IntPtr hwnd, CancellationToken cancellationToken)
        {
            var tabBag = new ConcurrentBag<BrowserTab>();
            try
            {
                if (cancellationToken.IsCancellationRequested)
                    return new List<BrowserTab>();

                var elementConditions = new OrCondition(
                    new PropertyCondition(AutomationElement.ClassNameProperty, "EdgeVerticalTabContainerView"),
                    new PropertyCondition(AutomationElement.ClassNameProperty, "EdgeTabStripRegionView")
                );

                var matchedElements = mainWindow.FindAll(TreeScope.Descendants, elementConditions);

                if (matchedElements.Count == 0)
                    return new List<BrowserTab>();

                if (cancellationToken.IsCancellationRequested)
                    return new List<BrowserTab>();

                Parallel.ForEach(matchedElements.Cast<AutomationElement>(), new ParallelOptions { CancellationToken = cancellationToken }, element =>
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    var stack = new Stack<AutomationElement>();
                    stack.Push(element);

                    while (stack.Count > 0)
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        var current = stack.Pop();
                        // Only check children, not all descendants, for performance
                        var child = TreeWalker.RawViewWalker.GetFirstChild(current);
                        while (child != null)
                        {
                            cancellationToken.ThrowIfCancellationRequested();

                            // Check if an Edge tab item
                            if (child.Current.ClassName == "EdgeTab" &&
                                child.Current.ControlType == ControlType.TabItem)
                            {
                                var tab = CreateTabFromElement(child, process, 0, hwnd, isTabMinimized: true);
                                if (tab != null)
                                    tabBag.Add(tab);
                            }
                            stack.Push(child);
                            child = TreeWalker.RawViewWalker.GetNextSibling(child);
                        }
                    }
                });
            }
            catch (ElementNotAvailableException ex)
            {
                Console.Error.WriteLine($"Element not available: {ex}");
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error getting tabs from minimized window: {ex}");
            }

            return new List<BrowserTab>(tabBag);
        }

        /// <summary>
        /// Creates a BrowserTab object from an AutomationElement representing a tab.
        /// </summary>
        /// <param name="tabElement">AutomationElement for the tab.</param>
        /// <param name="process">Process object for the browser.</param>
        /// <param name="index">Tab index.</param>
        /// <param name="hwnd">The window handle for restoring the window before activating the tab.</param>
        /// <param name="isTabMinimized">Is the tab part of a minimized window</param>
        /// <returns>BrowserTab object or null if invalid.</returns>
        private static BrowserTab? CreateTabFromElement(AutomationElement tabElement, Process process, int index, IntPtr hwnd = default, bool isTabMinimized = false)
        {
            try
            {
                var name = tabElement.GetCurrentPropertyValue(AutomationElement.NameProperty) as string;
                if (string.IsNullOrEmpty(name) ||
                    name.Equals("New Tab", StringComparison.OrdinalIgnoreCase) ||
                    name.IndexOf("about:blank", StringComparison.OrdinalIgnoreCase) >= 0)
                    return null;

                return new BrowserTab
                {
                    Id = $"{process.Id}_{index}",
                    Title = name,
                    IsMinimized = isTabMinimized,
                    AutomationElement = tabElement,
                    Hwnd = hwnd,
                    BrowserName = process.ProcessName
                };
            }
            catch (ElementNotAvailableException ex)
            {
                Console.Error.WriteLine($"Element not available: {ex}");
                return null;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error creating tab from element: {ex}");
                return null;
            }
        }

        /// <summary>
        /// Safely enumerates top level window handles and process IDs.
        /// </summary>
        private static List<(IntPtr hwnd, uint pid)> EnumerateAllWindows(CancellationToken cancellationToken)
        {
            var windowHandles = new List<(IntPtr hwnd, uint pid)>();
            try
            {
                NativeMethods.EnumWindows((hwnd, lParam) =>
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    uint pid;
                    NativeMethods.GetWindowThreadProcessId(hwnd, out pid);
                    windowHandles.Add((hwnd, pid));
                    return true;
                }, IntPtr.Zero);
            }
            catch { }

            if (windowHandles.Count == 0)
            {
                try
                {
                    IntPtr hDesktop = NativeMethods.OpenDesktop("Default", 0, false, NativeMethods.DESKTOP_ALL_ACCESS);
                    if (hDesktop != IntPtr.Zero)
                    {
                        NativeMethods.EnumDesktopWindows(hDesktop, (hwnd, lParam) =>
                        {
                            cancellationToken.ThrowIfCancellationRequested();
                            uint pid;
                            NativeMethods.GetWindowThreadProcessId(hwnd, out pid);
                            windowHandles.Add((hwnd, pid));
                            return true;
                        }, IntPtr.Zero);
                    }
                }
                catch { }
            }

            return windowHandles;
        }

        /// <summary>
        /// Finds all top-level browser windows for Chromium and Firefox type browsers.
        /// </summary>
        /// <param name="cancellationToken">Token to cancel the operation.</param>
        /// <returns>List of tuples containing window handle and process ID.</returns>
        private static List<(IntPtr hwnd, int processId, string browserTypeName)> GetAllBrowserWindows(CancellationToken cancellationToken)
        {
            var browserWindows = new ConcurrentBag<(IntPtr, int, string)>();

            if (cancellationToken.IsCancellationRequested)
                return new List<(IntPtr, int, string)>();

            var windowHandles = EnumerateAllWindows(cancellationToken);

            if (cancellationToken.IsCancellationRequested)
                return new List<(IntPtr, int, string)>();

            Parallel.ForEach(
                windowHandles,
                new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount, CancellationToken = cancellationToken },
                window =>
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    try
                    {
                        var process = Process.GetProcessById((int)window.pid);
                        if (ChromiumProcessNames.Contains(process.ProcessName) || FirefoxProcessNames.Contains(process.ProcessName))
                        {
                            int length = NativeMethods.GetWindowTextLength(window.hwnd);
                            if (length > 0)
                            {
                                if (process.ProcessName.Equals(FirefoxName, StringComparison.OrdinalIgnoreCase))
                                {
                                    browserWindows.Add((window.hwnd, (int)window.pid, FirefoxName));
                                }
                                else
                                {
                                    browserWindows.Add((window.hwnd, (int)window.pid, ChromiumName));
                                }
                            }
                        }
                    }
                    catch (ArgumentException)
                    {
                        // Process might have exited, ignore
                    }
                });

            return new List<(IntPtr, int, string)>(browserWindows);
        }

        /// <summary>
        /// Finds all top-level Chromium browser windows on the system.
        /// </summary>
        /// <param name="cancellationToken">Token to cancel the operation.</param>
        /// <returns>List of tuples containing window handle and process ID.</returns>
        private static List<(IntPtr hwnd, int processId)> GetAllChromiumWindows(CancellationToken cancellationToken)
        {
            var browserWindows = new ConcurrentBag<(IntPtr, int)>();

            if (cancellationToken.IsCancellationRequested)
                return new List<(IntPtr, int)>();

            var windowHandles = EnumerateAllWindows(cancellationToken);

            if (cancellationToken.IsCancellationRequested)
                return new List<(IntPtr, int)>();

            Parallel.ForEach(
                windowHandles,
                new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount, CancellationToken = cancellationToken },
                window =>
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    try
                    {
                        var process = Process.GetProcessById((int)window.pid);
                        if (ChromiumProcessNames.Contains(process.ProcessName))
                        {
                            int length = NativeMethods.GetWindowTextLength(window.hwnd);
                            if (length > 0)
                            {
                                browserWindows.Add((window.hwnd, (int)window.pid));
                            }
                        }
                    }
                    catch (ArgumentException)
                    {
                        // Process might have exited, ignore
                    }
                });

            return new List<(IntPtr, int)>(browserWindows);
        }

        /// <summary>
        /// Finds all top-level Firefox browser windows on the system.
        /// </summary>
        /// <param name="cancellationToken">Token to cancel the operation.</param>
        /// <returns>List of tuples containing window handle and process ID.</returns>
        private static List<(IntPtr hwnd, int processId)> GetAllFirefoxWindows(CancellationToken cancellationToken)
        {
            var browserWindows = new ConcurrentBag<(IntPtr, int)>();

            if (cancellationToken.IsCancellationRequested)
                return new List<(IntPtr, int)>();

            var windowHandles = EnumerateAllWindows(cancellationToken);

            if (cancellationToken.IsCancellationRequested)
                return new List<(IntPtr, int)>();

            Parallel.ForEach(
                windowHandles,
                new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount, CancellationToken = cancellationToken },
                window =>
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    try
                    {
                        var process = Process.GetProcessById((int)window.pid);
                        if (FirefoxProcessNames.Contains(process.ProcessName))
                        {
                            int length = NativeMethods.GetWindowTextLength(window.hwnd);
                            if (length > 0)
                            {
                                browserWindows.Add((window.hwnd, (int)window.pid));
                            }
                        }
                    }
                    catch (ArgumentException)
                    {
                        // Process might have exited, ignore
                    }
                });

            return new List<(IntPtr, int)>(browserWindows);
        }


        /// <summary>
        /// Determines whether the specified window is minimized.
        /// </summary>
        /// <param name="hwnd">Window handle.</param>
        /// <returns>True if the window is minimized; otherwise, false.</returns>
        private static bool IsWindowMinimized(IntPtr hwnd)
        {
            var placement = new NativeMethods.WINDOWPLACEMENT();
            placement.length = Marshal.SizeOf(typeof(NativeMethods.WINDOWPLACEMENT));
            if (NativeMethods.GetWindowPlacement(hwnd, ref placement))
                return placement.showCmd == NativeMethods.SW_SHOWMINIMIZED;
            return false;
        }
    }
}
