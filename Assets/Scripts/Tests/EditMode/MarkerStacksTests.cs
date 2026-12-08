using System.Collections.Generic;
using AstralDeep.SystemView;
using NUnit.Framework;
using UnityEngine;

namespace AstralDeep.Tests
{
    public sealed class MarkerStacksTests
    {
        private static readonly Rect Bounds = new Rect(0f, -1080f, 1920f, 1080f);

        private static MarkerStacks Arrange(MarkerStacks stacks, params Vector2?[] points)
        {
            stacks.Arrange(new List<Vector2?>(points), Bounds, 10f);
            return stacks;
        }

        [Test]
        public void Markers_apart_stay_on_their_points()
        {
            MarkerStacks stacks = Arrange(new MarkerStacks(18f), new Vector2(100f, -100f), new Vector2(200f, -100f), null);
            Assert.That(stacks.Position(0), Is.EqualTo(new Vector2(100f, -100f)));
            Assert.That(stacks.Position(1), Is.EqualTo(new Vector2(200f, -100f)));
            Assert.That(stacks.IsShown(2), Is.False);
        }

        [Test]
        public void Crowded_markers_keep_their_order_when_the_points_cross()
        {
            var stacks = new MarkerStacks(18f);
            foreach (float shift in new[] { -5f, 5f, -5f })
            {
                Arrange(stacks, new Vector2(500f, -500f), new Vector2(500f + shift, -500f + shift), new Vector2(500f - shift, -500f - shift));
                for (int i = 0; i < 3; i++)
                    Assert.That(Vector2.Distance(stacks.Position(i), new Vector2(500f, -500f - 18f * i)), Is.LessThan(0.01f));
            }
        }

        [Test]
        public void A_stack_comes_apart_later_than_it_forms()
        {
            var first = new Vector2(500f, -500f);
            var near = new Vector2(522f, -500f);
            Assert.That(Arrange(new MarkerStacks(18f), first, near).Position(1), Is.EqualTo(near));

            var stacks = new MarkerStacks(18f);
            Arrange(stacks, first, new Vector2(510f, -500f));
            Assert.That(Arrange(stacks, first, near).Position(1).x, Is.EqualTo(500f).Within(0.01f));
            Assert.That(Arrange(stacks, first, new Vector2(600f, -500f)).Position(1).x, Is.EqualTo(600f).Within(0.01f));
        }

        [Test]
        public void A_planet_passing_by_does_not_pull_a_moon_out_of_its_stack()
        {
            var planet = new Vector2(500f, -500f);
            for (float y = -380f; y >= -640f; y -= 4f)
            {
                var stacks = new MarkerStacks(18f);
                for (float x = 400f; x <= 600f; x += 4f)
                {
                    Arrange(stacks, new Vector2(x, y), planet, planet, planet, planet);
                    for (int i = 2; i < 5; i++)
                    {
                        Vector2 step = stacks.Position(i - 1) - stacks.Position(i);
                        Assert.That(Vector2.Distance(step, new Vector2(0f, 18f)), Is.LessThan(0.01f), $"{i} at {x}, {y}");
                    }
                }
            }
        }

        [Test]
        public void Many_markers_in_a_corner_stay_in_view_without_overlap()
        {
            var points = new Vector2?[20];
            for (int i = 0; i < points.Length; i++)
                points[i] = new Vector2(1915f, -1075f);
            MarkerStacks stacks = Arrange(new MarkerStacks(18f), points);
            for (int i = 0; i < points.Length; i++)
            {
                Vector2 a = stacks.Position(i);
                Assert.That(a.x + 18f, Is.LessThanOrEqualTo(1920.01f));
                Assert.That(a.y - 18f, Is.GreaterThanOrEqualTo(-1080.01f));
                for (int j = 0; j < i; j++)
                    Assert.That(Vector2.Distance(a, stacks.Position(j)), Is.GreaterThan(17.9f));
            }
        }
    }
}
