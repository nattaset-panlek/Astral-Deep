using UnityEngine;

namespace AstralDeep.SystemView
{
    /// <summary>Which way a ship curves to pass round a sphere it may not enter, instead of turning back from it.</summary>
    public static class CollisionAvoidance
    {
        #region Constants
        // Aim a little wide of the sphere, so a ship that turns late still misses it.
        private const float Clearance = 1.02f;
        private const float Climb = 0.6f;
        private const float ClimbingOut = 0.3f;
        private const float LeastSideways = 0.02f;
        private const float TurnMargin = 1.5f;
        private const float SlowestSpeed = 15f;
        private const float SpeedInside = 40f;
        #endregion

        #region Public API
        /// <summary>
        /// False when the way is clear. toCentre and toGoal are relative to the ship; without a goal it flies where it points.
        /// lookAhead is how far from the sphere's surface it starts to turn.
        /// </summary>
        public static bool TrySteer(Vector3 toCentre, float radius, Vector3 forward, Vector3 right, Vector3? toGoal, float lookAhead,
            out Vector3 direction)
        {
            direction = forward;
            float distance = toCentre.magnitude;
            if (distance - radius > lookAhead)
                return false;

            Vector3 inward = distance > 0f ? toCentre / distance : forward;
            Vector3 wanted = toGoal.HasValue ? toGoal.Value.normalized : forward;
            if (distance <= radius)
            {
                if (Vector3.Dot(forward, inward) < -ClimbingOut && Vector3.Dot(wanted, inward) <= 0f)
                    return false;
                direction = Leave(-inward, forward, right);
                return true;
            }

            float along = distance * Vector3.Dot(wanted, inward);
            float miss = distance * Vector3.Cross(wanted, inward).magnitude;
            if (along <= 0f || miss >= radius)
                return false;
            if (toGoal.HasValue && toGoal.Value.magnitude < along - Mathf.Sqrt(radius * radius - miss * miss))
                return false; // it gets there first

            float edge = Mathf.Asin(Mathf.Min(1f, radius * Clearance / distance));
            direction = inward * Mathf.Cos(edge) + Sideways(inward, wanted, forward, right) * Mathf.Sin(edge);
            return true;
        }

        /// <summary>Keeps going sideways while climbing in the outward direction.</summary>
        public static Vector3 Leave(Vector3 outward, Vector3 forward, Vector3 right) =>
            (Sideways(outward, forward, forward, right) + outward * Climb).normalized;

        /// <summary>The speed at which a ship this far from the sphere's surface can still make the turn. Never zero.</summary>
        public static float SpeedLimit(float room, Vector3 forward, Vector3 direction, float turnRate)
        {
            float needed = 1f - Vector3.Dot(forward, direction);
            if (needed < 0.001f)
                return float.PositiveInfinity;
            return room <= 0f ? SpeedInside : Mathf.Max(SlowestSpeed, turnRate * Mathf.Deg2Rad * room / needed / TurnMargin);
        }
        #endregion

        #region Private Methods
        /// <summary>The side to pass on: the goal's, or else the one the ship already leans to.</summary>
        private static Vector3 Sideways(Vector3 axis, Vector3 wanted, Vector3 forward, Vector3 right)
        {
            foreach (Vector3 lead in new[] { wanted, forward, right })
            {
                Vector3 side = Vector3.ProjectOnPlane(lead, axis);
                if (side.magnitude > LeastSideways)
                    return side.normalized;
            }
            return Vector3.Cross(axis, right).normalized;
        }
        #endregion
    }
}
