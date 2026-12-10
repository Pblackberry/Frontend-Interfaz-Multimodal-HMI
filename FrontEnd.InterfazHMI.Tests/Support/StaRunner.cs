using System.Runtime.ExceptionServices;

namespace FrontEnd.InterfazHMI.Tests.Support;

internal static class StaRunner
{
    public static void Run(Action action)
    {
        Exception? error = null;

        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                error = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.IsBackground = true;
        thread.Start();
        thread.Join();

        if (error is not null)
        {
            // Conserva la pila original para que xUnit muestre el fallo real
            ExceptionDispatchInfo.Capture(error).Throw();
        }
    }
}
