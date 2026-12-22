namespace Smart.WinUI.Hosting;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;

#pragma warning disable CA1812
internal sealed partial class ApplicationHostingService<TApp> : BackgroundService
    where TApp : Application
{
    private readonly IServiceProvider serviceProvider;

    private readonly IHostApplicationLifetime hostApplicationLifetime;

    private readonly TaskCompletionSource tcs = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public ApplicationHostingService(IServiceProvider serviceProvider, IHostApplicationLifetime hostApplicationLifetime)
    {
        this.serviceProvider = serviceProvider;
        this.hostApplicationLifetime = hostApplicationLifetime;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var thread = new Thread(() =>
        {
            var registration = default(CancellationTokenRegistration);
            var unhandledException = default(Exception);
#pragma warning disable CA1031
            try
            {
                WinRT.ComWrappersSupport.InitializeComWrappers();
                Application.Start(_ =>
                {
                    var queue = DispatcherQueue.GetForCurrentThread();
                    SynchronizationContext.SetSynchronizationContext(new DispatcherQueueSynchronizationContext(queue));
                    var app = serviceProvider.GetRequiredService<TApp>();
                    app.UnhandledException += (_, e) =>
                    {
                        if (!e.Handled)
                        {
                            e.Handled = true;
                            unhandledException ??= e.Exception;
                            queue.TryEnqueue(app.Exit);
                        }
                    };
                    registration = stoppingToken.Register(() => queue.TryEnqueue(app.Exit));
                });

                if (unhandledException is null)
                {
                    tcs.TrySetResult();
                }
                else
                {
                    tcs.TrySetException(unhandledException);
                }
            }
            catch (Exception ex)
            {
                tcs.TrySetException(ex);
            }
            finally
            {
                registration.Dispose();
                hostApplicationLifetime.StopApplication();
            }
#pragma warning restore CA1031
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return tcs.Task;
    }
}
#pragma warning restore CA1812
