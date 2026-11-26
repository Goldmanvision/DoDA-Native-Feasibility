using System;
using System.Diagnostics;
using System.Globalization;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using DoDA.NativeFeasibility.Xaml;

namespace DoDA.NativeFeasibility.WindowLifecycle;

internal static class Program
{
    [STAThread]
    private static int Main()
    {
        try
        {
            Console.WriteLine("CHECKPOINT: MAIN_ENTERED");
            Console.WriteLine("RUNTIME_VERSION: " + Environment.Version);
            Console.WriteLine("PROCESS_64BIT: " + Environment.Is64BitProcess);
            Console.WriteLine("APARTMENT: " +
                Thread.CurrentThread.GetApartmentState());

            if (Thread.CurrentThread.GetApartmentState() !=
                ApartmentState.STA)
            {
                throw new InvalidOperationException("STA required.");
            }
            Console.WriteLine("CHECKPOINT: STA_CONFIRMED");

            var app = new Application
            {
                ShutdownMode = ShutdownMode.OnMainWindowClose
            };
            Console.WriteLine("PROBE_ASSEMBLY: " +
                typeof(ProbeControl).Assembly.Location);

            var control = new ProbeControl();
            Console.WriteLine("CHECKPOINT: CONTROL_CONSTRUCTED");

            if (control.Content is not Grid grid)
            {
                throw new InvalidOperationException(
                    "Expected Grid content.");
            }
            TextBlock? text = null;
            foreach (UIElement child in grid.Children)
            {
                if (child is TextBlock candidate)
                {
                    text = candidate;
                }
            }
            if (grid.Children.Count != 1 || text is null ||
                !string.Equals(
                    text.Text,
                    "DoDA XAML compilation probe",
                    StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "Unexpected probe content.");
            }
            Console.WriteLine("CHECKPOINT: CONTENT_VERIFIED");

            var window = new Window
            {
                Title = "DoDA Feasibility - Window Lifecycle",
                Width = 640,
                Height = 240,
                ResizeMode = ResizeMode.NoResize,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                ShowActivated = false,
                Content = control
            };
            Console.WriteLine("CHECKPOINT: WINDOW_CREATED");

            bool loaded = false;
            bool rendered = false;
            bool automaticClose = false;
            bool closed = false;
            Exception? dispatcherFailure = null;
            var displayWatch = new Stopwatch();
            var timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(5)
            };

            window.Loaded += (_, _) =>
            {
                if (loaded) return;
                loaded = true;
                Console.WriteLine("CHECKPOINT: WINDOW_LOADED");
            };
            window.ContentRendered += (_, _) =>
            {
                if (rendered) return;
                rendered = true;
                Console.WriteLine("CHECKPOINT: CONTENT_RENDERED");
                displayWatch.Start();
                timer.Start();
            };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                automaticClose = true;
                Console.WriteLine("DISPLAY_ELAPSED_MS: " +
                    displayWatch.Elapsed.TotalMilliseconds.ToString(
                        "F0", CultureInfo.InvariantCulture));
                Console.WriteLine("CHECKPOINT: AUTO_CLOSE_REQUESTED");
                window.Close();
            };
            window.Closed += (_, _) =>
            {
                timer.Stop();
                displayWatch.Stop();
                closed = true;
                Console.WriteLine("CHECKPOINT: WINDOW_CLOSED");
            };
            app.DispatcherUnhandledException += (_, args) =>
            {
                dispatcherFailure = args.Exception;
                args.Handled = true;
                Console.Error.WriteLine(
                    "DISPATCHER_EXCEPTION: " + args.Exception);
                timer.Stop();
                app.Shutdown(2);
            };

            Console.WriteLine("CHECKPOINT: RUN_REQUESTED");
            int runExitCode = app.Run(window);
            timer.Stop();
            Console.WriteLine("APPLICATION_RUN_EXIT: " + runExitCode);
            Console.WriteLine("CHECKPOINT: RUN_RETURNED");

            if (dispatcherFailure is not null)
            {
                throw new InvalidOperationException(
                    "Dispatcher failure.", dispatcherFailure);
            }
            if (runExitCode != 0 || !loaded || !rendered ||
                !automaticClose || !closed)
            {
                throw new InvalidOperationException(
                    "Required lifecycle was not completed.");
            }

            Console.WriteLine("RESULT: WINDOW_LIFECYCLE_PASS");
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine("RESULT: WINDOW_LIFECYCLE_FAIL");
            Console.Error.WriteLine(exception.ToString());
            return 1;
        }
    }
}
