using System.Collections.Generic;
using UnityEngine;

namespace AstralDeep.SystemView
{
    /// <summary>
    /// Keeps markers that would cover each other readable: they stack in columns below the first of them, always in list order,
    /// so nothing swaps places while the camera moves. Points are the markers' top-left corners, Y up.
    /// </summary>
    public sealed class MarkerStacks
    {
        #region Types
        private sealed class Stack
        {
            public readonly List<int> Members = new List<int>();
            public Rect Area;
        }
        #endregion

        #region Constants
        private const int Rows = 6;
        /// <summary>Stacked markers come apart only this much later than they came together, so the limit does not flicker.</summary>
        private const float Hold = 8f;
        private const float GlideRate = 14f;
        #endregion

        #region State
        private readonly float _step;
        private readonly List<Stack> _stacks = new List<Stack>();
        private int[] _groups = new int[0];
        private int[] _oldGroups = new int[0];
        private Vector2[] _offsets = new Vector2[0];
        private Vector2[] _positions = new Vector2[0];
        private int[] _columnsAfter = new int[0];
        #endregion

        #region Construction
        /// <summary>step: size of a marker plus the gap to the next.</summary>
        public MarkerStacks(float step) => _step = step;
        #endregion

        #region Public API
        /// <summary>Forgets the last layout, for another list of markers.</summary>
        public void Reset() => _groups = new int[0];

        /// <summary>Lays out one frame; null is a marker out of view.</summary>
        public void Arrange(IReadOnlyList<Vector2?> points, Rect bounds, float deltaTime)
        {
            Prepare(points.Count);
            _stacks.Clear();
            // First by where the bodies really are, so a stack that moves aside for another never loses a member.
            for (int i = 0; i < points.Count; i++)
            {
                if (!points[i].HasValue)
                    continue;

                var stack = new Stack();
                stack.Members.Add(i);
                for (int other = _stacks.Count - 1; other >= 0; other--)
                {
                    if (_stacks[other].Members.Exists(member => AreClose(member, i, points)))
                        Absorb(stack, other);
                }
                SetArea(stack, points, bounds);
                _stacks.Add(stack);
            }

            // Then whole stacks that cover each other; a merged one is larger, so it may reach one that was clear before.
            for (int i = 0; i < _stacks.Count; i++)
            {
                Stack stack = _stacks[i];
                int other = FindTouching(stack);
                if (other < 0)
                    continue;
                Absorb(stack, other);
                SetArea(stack, points, bounds);
                i = -1;
            }

            float glide = 1f - Mathf.Exp(-GlideRate * deltaTime);
            foreach (Stack stack in _stacks)
            {
                int columns = (stack.Members.Count + Rows - 1) / Rows;
                for (int slot = 0; slot < stack.Members.Count; slot++)
                {
                    int i = stack.Members[slot];
                    int column = slot / Rows;
                    Vector2 offset = new Vector2(stack.Area.xMin + column * _step, stack.Area.yMax - slot % Rows * _step) - points[i].Value;
                    _offsets[i] = _oldGroups[i] < 0 ? offset : Vector2.Lerp(_offsets[i], offset, glide);
                    _positions[i] = points[i].Value + _offsets[i];
                    _columnsAfter[i] = columns - 1 - column;
                    _groups[i] = stack.Members[0];
                }
            }
        }

        public bool IsShown(int marker) => marker >= 0 && marker < _groups.Length && _groups[marker] >= 0;

        public Vector2 Position(int marker) => _positions[marker];

        /// <summary>How much further right a label must start to clear the marker's stack.</summary>
        public float LabelShift(int marker) => _columnsAfter[marker] * _step;
        #endregion

        #region Private Methods
        private void Prepare(int count)
        {
            if (_groups.Length != count)
            {
                _groups = new int[count];
                _oldGroups = new int[count];
                _offsets = new Vector2[count];
                _positions = new Vector2[count];
                _columnsAfter = new int[count];
                System.Array.Fill(_groups, -1);
            }
            (_groups, _oldGroups) = (_oldGroups, _groups);
            System.Array.Fill(_groups, -1);
        }

        private void Absorb(Stack stack, int other)
        {
            stack.Members.AddRange(_stacks[other].Members);
            stack.Members.Sort();
            _stacks.RemoveAt(other);
        }

        private bool AreClose(int a, int b, IReadOnlyList<Vector2?> points)
        {
            Vector2 gap = points[a].Value - points[b].Value;
            float reach = _oldGroups[a] >= 0 && _oldGroups[a] == _oldGroups[b] ? _step + Hold : _step;
            return Mathf.Abs(gap.x) < reach && Mathf.Abs(gap.y) < reach;
        }

        private void SetArea(Stack stack, IReadOnlyList<Vector2?> points, Rect bounds)
        {
            int count = stack.Members.Count;
            var size = new Vector2((count + Rows - 1) / Rows, Mathf.Min(count, Rows)) * _step;
            Vector2 corner = points[stack.Members[0]].Value;
            float x = Mathf.Clamp(corner.x, bounds.xMin, Mathf.Max(bounds.xMin, bounds.xMax - size.x));
            float top = Mathf.Clamp(corner.y, Mathf.Min(bounds.yMax, bounds.yMin + size.y), bounds.yMax);
            stack.Area = new Rect(x, top - size.y, size.x, size.y);
        }

        private int FindTouching(Stack stack)
        {
            for (int i = 0; i < _stacks.Count; i++)
            {
                if (_stacks[i] == stack)
                    continue;
                Rect area = _stacks[i].Area;
                if (area.Overlaps(stack.Area))
                    return i;

                var held = new Rect(area.x - Hold, area.y - Hold, area.width + 2f * Hold, area.height + 2f * Hold);
                if (held.Overlaps(stack.Area) && WereTogether(stack, _stacks[i]))
                    return i;
            }
            return -1;
        }

        private bool WereTogether(Stack a, Stack b)
        {
            foreach (int first in a.Members)
            {
                foreach (int second in b.Members)
                {
                    if (_oldGroups[first] >= 0 && _oldGroups[first] == _oldGroups[second])
                        return true;
                }
            }
            return false;
        }
        #endregion
    }
}
