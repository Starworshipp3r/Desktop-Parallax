using System;

namespace Parallax;

internal sealed class Motion
{
    public double X, Y;
    public static double Zoom(double percent, double dx, double dy, double w, double h) =>
        Math.Max(percent / 100, 1 + 2 * Math.Max((dx + 1) / w, (dy + 1) / h));
    public static double Reveal(double elapsedMs)
    {
        double t = Math.Clamp(elapsedMs / 700, 0, 1);
        return t * t * (3 - 2 * t);
    }

    public static double Target(int position, int size, double limit) =>
        limit * (1 - 2.0 * position / Math.Max(1, size - 1));

    bool tracking;
    double entryTime, targetX, targetY, anchorX, anchorY;

    public void Suspend()
    {
        tracking = false;
        targetX = X;
        targetY = Y;
    }

    public bool Track(bool active, double x, double y, bool center, double elapsed, double smoothing)
    {
        double dt = Math.Clamp(elapsed, 0.001, 50);
        if (!active)
        {
            // Finish the movement already in progress without following the cursor over a window.
            tracking = false;
            if (center)
            {
                double decay = Math.Exp(-dt / smoothing);
                targetX *= decay;
                targetY *= decay;
                if (Math.Abs(targetX) + Math.Abs(targetY) < .05) targetX = targetY = 0;
            }
            return Step(targetX, targetY, dt, smoothing) || (center && (targetX != 0 || targetY != 0));
        }

        if (!tracking)
        {
            tracking = true;
            entryTime = 0;
            anchorX = targetX;
            anchorY = targetY;
            return Step(targetX, targetY, dt, smoothing) || X != x || Y != y;
        }

        double ramp = Math.Clamp(2 * smoothing, 120, 350);
        double gain = Math.Min(1, (entryTime + dt / 2) / ramp);
        entryTime = Math.Min(ramp, entryTime + dt);
        if (gain == 1)
        {
            targetX = x;
            targetY = y;
            return Step(x, y, dt, smoothing);
        }

        // Blend any remaining coast into the existing re-entry curve.
        double decayFactor = Math.Exp(-dt / smoothing);
        anchorX = Math.Clamp(anchorX, Math.Min(X, targetX), Math.Max(X, targetX));
        anchorY = Math.Clamp(anchorY, Math.Min(Y, targetY), Math.Max(Y, targetY));
        double weight = (1 - Math.Exp(-dt * gain / smoothing)) / (1 - decayFactor);
        targetX = anchorX + (x - anchorX) * weight;
        targetY = anchorY + (y - anchorY) * weight;
        X += (targetX - X) * (1 - decayFactor);
        Y += (targetY - Y) * (1 - decayFactor);
        return X != x || Y != y || targetX != X || targetY != Y;
    }
    public bool Step(double x, double y, double elapsed, double milliseconds)
    {
        double alpha = 1 - Math.Exp(-elapsed / milliseconds);
        X += (x - X) * alpha;
        Y += (y - Y) * alpha;
        if (Math.Abs(x - X) + Math.Abs(y - Y) > 0.05) return true;
        X = x;
        Y = y;
        return false;
    }
}
