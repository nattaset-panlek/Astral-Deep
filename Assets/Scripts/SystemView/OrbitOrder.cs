using AstralDeep.Core;
using Unity.Mathematics;

namespace AstralDeep.SystemView
{
    /// <summary>
    /// An orbit being placed around a body, station or point: a level circle around the target whose radius follows the pointer.
    /// Distances shown to the player are measured from the target's surface.
    /// </summary>
    public sealed class OrbitOrder
    {
        #region Constants
        // Distances snap to a 1-2-5 step about this many pixels wide, so the label reads in round numbers at any zoom.
        private const double SnapPixels = 3d;
        #endregion

        public OrbitOrder(string name, double3 center, double surfaceRadius, double minRadius, double radius, double3 ship)
        {
            Name = name;
            Center = center;
            SurfaceRadius = surfaceRadius;
            MinRadius = minRadius;
            Radius = math.max(minRadius, radius);
            double3 toShip = new double3(ship.x - center.x, 0d, ship.z - center.z);
            Direction = math.lengthsq(toShip) > 0d ? math.normalize(toShip) : new double3(0d, 0d, 1d);
        }

        #region Properties
        public string Name { get; }
        public double3 Center { get; }
        public double SurfaceRadius { get; }
        public double MinRadius { get; }
        public double Radius { get; private set; }

        /// <summary>Level direction from the target to the pointer.</summary>
        public double3 Direction { get; private set; }

        /// <summary>The point on the circle the player is dragging.</summary>
        public double3 Handle => Center + Direction * Radius;

        public double Altitude => Radius - SurfaceRadius;
        public bool IsAtMinimum => Radius <= MinRadius;
        public string Label => DistanceUnits.Format(Altitude) + (IsAtMinimum ? " MIN" : "");
        #endregion

        #region Public API
        /// <summary>Sets the radius to where a pointer ray meets the target's level plane. Keeps the last one if the ray misses it.</summary>
        public void Drag(double3 rayOrigin, double3 rayDirection, double metresPerPixel, double maxRadius)
        {
            double distance = (Center.y - rayOrigin.y) / rayDirection.y;
            if (!math.isfinite(distance) || distance <= 0d)
                return;

            double3 offset = rayOrigin + rayDirection * distance - Center;
            offset.y = 0d;
            double radius = math.length(offset);
            if (radius <= 0d || !math.isfinite(radius))
                return;

            Direction = offset / radius;
            double step = MoveOrderGizmo.NiceStep(metresPerPixel * SnapPixels);
            double altitude = math.round((radius - SurfaceRadius) / step) * step;
            Radius = math.max(MinRadius, math.min(maxRadius, SurfaceRadius + altitude));
        }

        /// <summary>Where a ship at this position joins the circle: its nearest point.</summary>
        public double3 EntryFrom(double3 ship)
        {
            double3 offset = new double3(ship.x - Center.x, 0d, ship.z - Center.z);
            return Center + (math.lengthsq(offset) > 0d ? math.normalize(offset) : Direction) * Radius;
        }
        #endregion
    }
}
