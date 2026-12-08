using AstralDeep.Ships;
using Unity.Mathematics;
using UnityEngine;

namespace AstralDeep.SystemView
{
    /// <summary>
    /// Maps the Unity scene (float metres, kept near the ship) onto the star system (double metres, star at the origin).
    /// <see cref="Origin"/> is where the scene's (0,0,0) sits in the system; <see cref="Rebase"/> moves it with the ship
    /// so floats near the camera stay precise anywhere in the system.
    /// </summary>
    public sealed class SystemSpace
    {
        /// <summary>The ship may drift this far, in metres, from the scene origin before it is moved back.</summary>
        public const float RebaseDistance = 5000f;

        /// <summary>System position of the scene's (0,0,0), in metres.</summary>
        public double3 Origin { get; set; }

        public double3 ToSystem(Vector3 local) => Origin + new double3(local.x, local.y, local.z);

        public Vector3 ToLocal(double3 system)
        {
            double3 local = system - Origin;
            return new Vector3((float)local.x, (float)local.y, (float)local.z);
        }

        /// <summary>
        /// If the ship is past <see cref="RebaseDistance"/>, moves the origin under it and the ship back to (0,0,0).
        /// shortcut: only the ship is shifted, as it is the one scene object that keeps a world position between frames;
        /// shift every object under one root once other ships or wrecks exist.
        /// </summary>
        public bool Rebase(Ship ship)
        {
            Vector3 offset = ship.transform.position;
            if (offset.magnitude <= RebaseDistance)
                return false;

            Origin = ToSystem(offset);
            ship.ShiftOrigin(-offset);
            return true;
        }
    }
}
