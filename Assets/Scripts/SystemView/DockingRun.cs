using System.Collections.Generic;
using AstralDeep.Core;
using UnityEngine;

namespace AstralDeep.SystemView
{
    /// <summary>The autopilot of docking and undocking: flies waypoints and ends in a given attitude. Station space.</summary>
    public sealed class DockingRun
    {
        #region Constants
        private const float TopSpeed = 300f;
        private const float CreepSpeed = 1.5f;
        private const float Braking = 8f;
        private const float TurnRate = 45f;
        private const float TurnEase = 2f;
        private const float LineUpSpeed = 10f;
        private const float HardBraking = 60f;
        private const float Burn = 25f;
        private const float PulseBraking = 22f;
        private const float BrakeTo = 0.8f;
        private const float CoastTo = 0.6f;
        private const float LandingBraking = 0.8f;
        private const float LandingSpeed = 1.5f;
        private const float LeavingSpeed = 20f;
        private const float LeavingDistance = 100f;
        private const float HangarLift = 3f;
        private const float TrailTime = 0.6f;
        private const float Settled = 0.05f;
        private const float IdlePower = 0.12f;
        private const float SwayRate = 3f;
        // How the ship wanders off its line and is brought back: metres and seconds.
        private const float FreeDistance = 35f;
        private const float MaxOffset = 7f;
        private const float PushSpeed = 3.5f;
        private const float Thrust = 5f;
        private const float DeadBand = 2f;
        private const float DriftLoss = 0.15f;
        private const float HullMargin = 15f;
        private const float OutsideMargin = 40f;
        private const int ArcSteps = 8;
        #endregion

        #region State
        private readonly List<Vector3> _points;
        private readonly Quaternion _finalRotation;
        private readonly System.Random _random;
        private readonly bool _isLanding;
        private readonly Vector3 _from;
        private int _next;
        private Vector3 _guide, _trail, _trailVelocity;
        private Quaternion _attitude;
        private Vector3 _offset, _drift, _thrust, _sway;
        private float _untilPush = 1f, _untilThrust;
        private bool _isBurning, _isBraking;
        #endregion

        #region Properties
        public Vector3 Position { get; private set; }
        public Quaternion Rotation { get; private set; }
        public float Speed { get; private set; }
        /// <summary>The part of its movement the ship can carry on with under its own power.</summary>
        public float ForwardSpeed => Mathf.Max(0f, Vector3.Dot(_trailVelocity, Rotation * Vector3.forward));
        /// <summary>How hard the engines burn, 0 to 1.</summary>
        public float Power { get; private set; }
        public bool IsDone { get; private set; }
        public IReadOnlyList<Vector3> Points => _points;
        #endregion

        #region Construction
        public DockingRun(Vector3 from, Quaternion rotation, IEnumerable<Vector3> points, Quaternion finalRotation, float speed = 0f, int seed = 0, bool isLanding = true)
        {
            _from = Position = _guide = _trail = from;
            Rotation = _attitude = rotation;
            Speed = speed;
            _trailVelocity = rotation * Vector3.forward * speed;
            _random = new System.Random(seed);
            _isLanding = isLanding;
            _points = new List<Vector3>(points);
            _finalRotation = finalRotation;
        }
        #endregion

        #region Public API
        /// <summary>The way to a bay; goes round outside the station when the straight line would cross it.</summary>
        // shortcut: only the way to the entry point is checked, add real path finding if ships visibly clip parts.
        public static List<Vector3> RouteTo(IReadOnlyList<StationBox> hull, Vector3 from, DockBay bay, Vector3 rest)
        {
            var points = new List<Vector3>();
            Vector3 straight = bay.Entry - from;
            if (StationAssembly.DistanceToHull(hull, from, straight.normalized, HullMargin) < straight.magnitude)
            {
                float radius = StationAssembly.Radius(hull) + OutsideMargin;
                for (int i = 0; i <= ArcSteps; i++)
                    points.Add(Vector3.Slerp(from.normalized, bay.Entry.normalized, i / (float)ArcSteps) * radius);
            }
            points.Add(bay.Entry);
            points.Add(rest);
            return points;
        }

        /// <summary>The way out of a bay: straight up off a pad, then ahead when nothing stands there; or out through a hangar's gate.</summary>
        public static List<Vector3> RouteOut(IReadOnlyList<StationBox> hull, DockBay bay, Vector3 rest)
        {
            Vector3 outward = (bay.Entry - bay.Pose.position).normalized;
            if (bay.IsHangar)
                return new List<Vector3> { rest + bay.Pose.rotation * Vector3.up * HangarLift, bay.Entry, bay.Entry + outward * LeavingDistance };

            Vector3 ahead = bay.Pose.rotation * Vector3.forward;
            bool isClear = StationAssembly.DistanceToHull(hull, bay.Entry, ahead, HullMargin) > LeavingDistance * 2f;
            return new List<Vector3> { bay.Entry, bay.Entry + (isClear ? ahead : outward) * LeavingDistance };
        }

        public void Tick(float deltaTime)
        {
            if (IsDone || deltaTime <= 0f)
                return;

            float left = Vector3.Distance(_guide, Target);
            for (int i = Mathf.Min(_next, _points.Count - 1) + 1; i < _points.Count; i++)
                left += Vector3.Distance(_points[i - 1], _points[i]);
            Vector3 travel = MoveGuide(left, deltaTime);
            // Far from both ends it drifts and corrects freely; near them it must be exact.
            float freedom = Mathf.SmoothStep(0f, 1f, Mathf.Min(left, Vector3.Distance(_guide, _from)) / FreeDistance);
            Drift(freedom, deltaTime);

            // Trails the guide, so a corner of the route becomes a curve.
            _trail = Vector3.SmoothDamp(_trail, _guide, ref _trailVelocity, TrailTime, float.PositiveInfinity, deltaTime);
            Position = _trail + _offset * freedom;

            // Leaving, it floats out as it stood. The last leg of a landing turns into the resting attitude, the others face where they go.
            Quaternion goal = !_isLanding || _next >= _points.Count - 1 || travel.sqrMagnitude < 1e-6f
                ? _finalRotation : Quaternion.LookRotation(travel, _finalRotation * Vector3.up);
            float angle = Quaternion.Angle(_attitude, goal);
            _attitude = Quaternion.RotateTowards(_attitude, goal, Mathf.Min(TurnRate, angle * TurnEase + 0.5f) * deltaTime);
            // It leans the way its thrusters push.
            Vector3 push = Quaternion.Inverse(_attitude) * _thrust;
            _sway = Vector3.Lerp(_sway, new Vector3(-push.y, push.x, -push.x * 2f) * freedom, 1f - Mathf.Exp(-SwayRate * deltaTime));
            Rotation = _attitude * Quaternion.Euler(_sway);

            float power = _thrust != Vector3.zero ? 0.5f : IdlePower;
            Power = Mathf.MoveTowards(Power, (_isBurning ? 1f : power) * Mathf.Lerp(0.3f, 1f, freedom), 2f * deltaTime);

            if (!_isLanding)
            {
                // Flies on from here; there is nothing to settle onto.
                IsDone = _next >= _points.Count;
                return;
            }
            if (_next < _points.Count || Vector3.Distance(_trail, Target) > Settled || angle > 0.3f)
                return;
            IsDone = true;
            Position = Target;
            Rotation = _finalRotation;
        }
        #endregion

        #region Private Methods
        private Vector3 Target => _points[Mathf.Min(_next, _points.Count - 1)];

        /// <summary>Moves the point the ship follows along the route: burns up to speed, coasts, burns again.</summary>
        private Vector3 MoveGuide(float left, float deltaTime)
        {
            float limit = Mathf.Clamp(Mathf.Sqrt(2f * Braking * left), CreepSpeed, TopSpeed);
            float braking = HardBraking;
            if (!_isLanding)
                limit = LeavingSpeed;
            else if (_next >= _points.Count - 1)
                limit = Mathf.Clamp(Mathf.Sqrt(2f * LandingBraking * left), LandingSpeed, limit);
            else
            {
                // Slows to line up in front of the bay before going in.
                float toEntry = left - Vector3.Distance(_points[_points.Count - 2], _points[_points.Count - 1]);
                // Coming in too fast, it brakes as hard as the distance left asks for.
                braking = Mathf.Max(braking, Speed * Speed / (2f * Mathf.Max(1f, toEntry)));
                limit = Mathf.Min(limit, Mathf.Sqrt(LineUpSpeed * LineUpSpeed + 2f * Braking * Mathf.Max(0f, toEntry)));
            }
            // In pulses, not one even slide: brakes below the limit, coasts up to it, burns when too slow.
            if (Speed >= limit)
                (_isBurning, _isBraking) = (false, true);
            else if (Speed < limit * BrakeTo)
                _isBraking = false;
            if (Speed < limit * CoastTo)
                _isBurning = true;
            float rate = Speed > limit * 1.2f ? braking : _isBraking ? PulseBraking : _isBurning ? -Burn : 0f;
            Speed = Mathf.Max(rate > 0f ? Mathf.Min(Speed, Mathf.Max(CreepSpeed, limit * 0.5f)) : CreepSpeed, Speed - rate * deltaTime);

            Vector3 before = _guide;
            float step = Speed * deltaTime;
            while (_next < _points.Count && step > 0f)
            {
                float gap = Vector3.Distance(_guide, _points[_next]);
                _guide = Vector3.MoveTowards(_guide, _points[_next], step);
                if (step < gap)
                    break;
                step -= gap;
                _next++;
            }
            return _guide - before;
        }

        /// <summary>Pushed off line now and then, the ship answers late with a short burst that rarely cancels it exactly.</summary>
        private void Drift(float freedom, float deltaTime)
        {
            _untilPush -= deltaTime;
            if (_untilPush <= 0f)
            {
                _untilPush = Range(1f, 2.5f);
                _drift += new Vector3(Range(-1f, 1f), Range(-1f, 1f), Range(-0.4f, 0.4f)) * PushSpeed * freedom;
            }

            _untilThrust -= deltaTime;
            if (_untilThrust <= 0f)
            {
                Vector3 expected = _offset + _drift;
                bool isOff = expected.magnitude > DeadBand;
                // On for a burst, then off until it is out of line again.
                _thrust = isOff && _thrust == Vector3.zero ? -expected.normalized * Range(0.7f, 1.4f) * Thrust : Vector3.zero;
                _untilThrust = Range(0.25f, 0.6f);
            }
            _drift = (_drift + _thrust * deltaTime) * Mathf.Exp(-DriftLoss * deltaTime);
            _offset = Vector3.ClampMagnitude(_offset + _drift * deltaTime, MaxOffset);
        }

        private float Range(float min, float max) => Mathf.Lerp(min, max, (float)_random.NextDouble());
        #endregion
    }
}
