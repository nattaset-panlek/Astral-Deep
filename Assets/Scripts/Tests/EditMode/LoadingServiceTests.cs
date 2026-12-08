using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using AstralDeep.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace AstralDeep.Tests
{
    public sealed class LoadingServiceTests
    {
        private LoadingService _loading;
        private List<(float progress, float cover)> _frames;
        private float _delta;

        [SetUp]
        public void SetUp()
        {
            _frames = new List<(float, float)>();
            _delta = 0.05f;
            // Every frame completes at once, so RunAsync returns a finished task and _frames is its trace.
            _loading = new LoadingService(() =>
            {
                _frames.Add((_loading.Progress, _loading.Cover));
                return Task.CompletedTask;
            }, () => _delta);
        }

        [Test]
        public void Progress_follows_the_weights_and_never_goes_back()
        {
            var seen = new List<float>();
            var first = new LoadStep("a", 1f, report =>
            {
                report(0.5f);
                seen.Add(_loading.Progress);
                report(0.2f);
                seen.Add(_loading.Progress);
                return Task.CompletedTask;
            });
            LoadStep second = LoadStep.Do("b", 3f, () => seen.Add(_loading.Progress));

            Assert.IsTrue(Run(LoadScreenKind.Progress, first, second));

            Assert.AreEqual(0.125f, seen[0], 1e-5f);
            Assert.AreEqual(0.125f, seen[1], 1e-5f, "a lower report must not move the bar back");
            Assert.AreEqual(0.25f, seen[2], 1e-5f);
            Assert.AreEqual(1f, _loading.Progress, 1e-5f);
        }

        [Test]
        public void A_second_request_while_loading_is_refused()
        {
            bool? nested = null;
            bool ran = false;
            LogAssert.Expect(LogType.Error, new Regex("already loading"));

            Run(LoadScreenKind.Progress, LoadStep.Do("outer", 1f,
                () => nested = Run(LoadScreenKind.Progress, LoadStep.Do("inner", 1f, () => ran = true))));

            Assert.AreEqual(false, nested);
            Assert.IsFalse(ran);
        }

        [Test]
        public void A_failing_step_stops_the_load_and_uncovers_the_screen()
        {
            bool ran = false;
            LogAssert.Expect(LogType.Exception, new Regex("boom"));

            bool succeeded = Run(LoadScreenKind.Progress,
                LoadStep.Do("bad", 1f, () => throw new InvalidOperationException("boom")),
                LoadStep.Do("after", 1f, () => ran = true));

            Assert.IsFalse(succeeded);
            Assert.IsFalse(ran);
            Assert.IsFalse(_loading.IsLoading);
            Assert.AreEqual(0f, _loading.Cover);
        }

        [Test]
        public void A_failing_transition_stays_covered()
        {
            LogAssert.Expect(LogType.Exception, new Regex("boom"));
            var request = new LoadRequest(LoadScreenKind.Progress, "title", "subtitle",
                LoadStep.Do("bad", 1f, () => throw new InvalidOperationException("boom")))
            {
                KeepsCoverOnFailure = true,
            };

            Assert.IsFalse(_loading.RunAsync(request).Result);

            Assert.AreEqual(1f, _loading.Cover);
            Assert.IsTrue(_loading.IsLoading);
        }

        [Test]
        public void A_failing_boot_stays_covered()
        {
            LogAssert.Expect(LogType.Exception, new Regex("boom"));

            Assert.IsFalse(Run(LoadScreenKind.Boot, LoadStep.Do("bad", 1f, () => throw new InvalidOperationException("boom"))));

            Assert.AreEqual(1f, _loading.Cover);
        }

        [Test]
        public void Boot_is_covered_from_the_first_frame()
        {
            Run(LoadScreenKind.Boot, LoadStep.Do("a", 1f, () => { }));

            Assert.AreEqual(1f, _frames[0].cover);
            Assert.AreEqual(0f, _loading.Cover);
        }

        [Test]
        public void The_screen_stays_up_for_the_minimum_time()
        {
            Run(LoadScreenKind.Progress, LoadStep.Do("a", 1f, () => { }));

            int covered = _frames.FindAll(frame => frame.cover >= 1f).Count;
            Assert.GreaterOrEqual(covered * _delta, 0.6f - 1e-4f);
        }

        [Test]
        public void A_long_frame_does_not_skip_a_fade()
        {
            _delta = 5f;

            Run(LoadScreenKind.Progress, LoadStep.Do("a", 1f, () => { }));

            int partly = _frames.FindAll(frame => frame.cover > 0f && frame.cover < 1f).Count;
            // 0.2 s in and 0.4 s out at no more than 0.05 s a frame.
            Assert.GreaterOrEqual(partly, 3 + 7);
            int covered = _frames.FindAll(frame => frame.cover >= 1f).Count;
            Assert.GreaterOrEqual(covered, 12);
        }

        [Test]
        public void Cancelling_ends_quietly()
        {
            bool ran = false;

            bool succeeded = Run(LoadScreenKind.Progress,
                LoadStep.Do("a", 1f, () => throw new OperationCanceledException()),
                LoadStep.Do("after", 1f, () => ran = true));

            Assert.IsFalse(succeeded);
            Assert.IsFalse(ran);
            Assert.IsFalse(_loading.IsLoading);
            Assert.AreEqual(0f, _loading.Cover);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void Cancelling_between_frames_ends_quietly()
        {
            // What stopping Play does: the frame wait itself is cancelled.
            int frames = 0;
            _loading = new LoadingService(
                () => ++frames > 2 ? Task.FromCanceled(new CancellationToken(true)) : Task.CompletedTask,
                () => _delta);

            Assert.IsFalse(Run(LoadScreenKind.Boot, LoadStep.Do("a", 1f, () => { })));

            Assert.IsFalse(_loading.IsLoading);
            Assert.AreEqual(0f, _loading.Cover);
            LogAssert.NoUnexpectedReceived();
        }

        private bool Run(LoadScreenKind kind, params LoadStep[] steps)
        {
            Task<bool> task = _loading.RunAsync(new LoadRequest(kind, "title", "subtitle", steps));
            // Blocking on an unfinished task would deadlock the Editor.
            Assert.IsTrue(task.IsCompleted, "RunAsync did not finish synchronously");
            return task.Result;
        }
    }
}
