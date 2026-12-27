using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Threading;
using Microsoft.Win32.SafeHandles;

namespace Parallax;

internal sealed class FrameClock : IDisposable
{
    [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern SafeWaitHandle CreateWaitableTimerEx(nint attributes, string? name, uint flags, uint access);
    [DllImport("kernel32")] static extern bool SetWaitableTimer(SafeWaitHandle timer, ref long due, int period, nint callback, nint arg, bool resume);
    [DllImport("kernel32")] static extern bool CancelWaitableTimer(SafeWaitHandle timer);
    readonly EventWaitHandle signal = new(false, EventResetMode.AutoReset);
    readonly DispatcherTimer fallback = new(DispatcherPriority.Background);
    readonly Dispatcher ui = Dispatcher.CurrentDispatcher;
    readonly Action tick;
    readonly RegisteredWaitHandle? registration;
    bool armed;

    public FrameClock(Action callback)
    {
        tick = callback;
        var handle = CreateWaitableTimerEx(0, null, 2, 0x100002);
        if (!handle.IsInvalid)
        {
            signal.SafeWaitHandle = handle;
            registration = ThreadPool.RegisterWaitForSingleObject(signal, (_, _) => ui.BeginInvoke(DispatcherPriority.Background, (Action)Fire), null, Timeout.Infinite, false);
        }
        else handle.Dispose();
        fallback.Tick += (_, _) => Fire();
    }

    void Fire()
    {
        fallback.Stop();
        if (!armed) return;
        armed = false;
        tick();
    }

    public void Start(double delay)
    {
        armed = true;
        long due = -(long)Math.Max(1, delay * 10000);
        if (delay < 36 && registration != null && SetWaitableTimer(signal.SafeWaitHandle, ref due, 0, 0, 0, false))
        {
            fallback.Stop();
            return;
        }
        fallback.Stop();
        fallback.Interval = TimeSpan.FromMilliseconds(Math.Ceiling(delay));
        fallback.Start();
    }

    public void Stop()
    {
        armed = false;
        fallback.Stop();
        if (registration != null) CancelWaitableTimer(signal.SafeWaitHandle);
    }

    public void Dispose()
    {
        Stop();
        registration?.Unregister(null);
        signal.Dispose();
    }
}
