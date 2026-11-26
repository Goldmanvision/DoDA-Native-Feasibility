using System;
using System.Threading;
using System.Windows.Controls;
using DoDA.NativeFeasibility.Xaml;

namespace DoDA.NativeFeasibility.Runtime;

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
            foreach (System.Windows.UIElement child in grid.Children)
            {
                if (child is TextBlock candidate)
                {
                    text = candidate;
                }
            }
            if (grid.Children.Count != 1 || text is null)
            {
                throw new InvalidOperationException(
                    "Expected exactly one TextBlock.");
            }
            if (!string.Equals(
                text.Text,
                "DoDA XAML compilation probe",
                StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "Unexpected TextBlock text.");
            }

            Console.WriteLine("CHECKPOINT: CONTENT_VERIFIED");
            Console.WriteLine("RESULT: XAML_RUNTIME_CONTENT_PASS");
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine("RESULT: XAML_RUNTIME_CONTENT_FAIL");
            Console.Error.WriteLine(exception.ToString());
            return 1;
        }
    }
}
