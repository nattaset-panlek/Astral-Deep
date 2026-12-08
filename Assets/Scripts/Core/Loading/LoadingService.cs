using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace AstralDeep.Core
{
    /// <summary>
    /// Runs load requests one at a time and holds the state a loading screen reads.
    /// It draws nothing, so Core does not depend on any UI.
    /// </summary>
    public sealed class LoadingService
    {
        #region Constants
        private const float FadeInSeconds = 0.2f;
        private const float FadeOutSeconds = 0.4f;
        private const float MinShownSeconds = 0.6f;
        // The frame after heavy work has a huge delta, which would finish a fade in one step.
        private const float MaxDelta = 0.05f;
        #endregion

        #region State
        private readonly Func<Task> _nextFrame;
        private readonly Func<float> _deltaTime;
        private float _shownSeconds;
        #endregion

        #region Properties
        /// <summary>True from the request until the screen is uncovered again.</summary>
        public bool IsLoading { get; private set; }

        /// <summary>The running request, or null.</summary>
        public LoadRequest Current { get; private set; }

        /// <summary>Name of the step being run, or null.</summary>
        public string Step { get; private set; }

        /// <summary>0..1, never goes back during one load.</summary>
        public float Progress { get; private set; }

        /// <summary>0 = game visible, 1 = fully covered.</summary>
        public float Cover { get; private set; }
        #endregion

        #region Construction
        /// <summary>The frame wait and the unscaled delta are passed in so tests can drive them.</summary>
        public LoadingService(Func<Task> nextFrame, Func<float> deltaTime)
        {
            _nextFrame = nextFrame;
            _deltaTime = deltaTime;
        }
        #endregion

        #region Public API
        /// <summary>Covers the screen, runs the steps in order and uncovers. False: refused, cancelled or a step failed.</summary>
        public async Task<bool> RunAsync(LoadRequest request)
        {
            if (IsLoading)
            {
                Debug.LogError($"{nameof(LoadingService)}: already loading, request '{request.Title}' refused.");
                return false;
            }

            IsLoading = true;
            Current = request;
            Progress = 0f;
            try
            {
                Cover = request.Kind == LoadScreenKind.Boot ? 1f : 0f;
                while (Cover < 1f)
                {
                    await NextFrame();
                    Cover = Mathf.MoveTowards(Cover, 1f, Delta() / FadeInSeconds);
                }

                _shownSeconds = 0f;
                // Lets the loading screen be drawn before the first heavy step.
                await NextFrame();

                bool succeeded = await RunSteps(request.Steps);
                if (succeeded)
                {
                    Progress = 1f;
                    while (_shownSeconds < MinShownSeconds)
                        await NextFrame();
                }
                else if (request.Kind == LoadScreenKind.Boot || request.KeepsCoverOnFailure)
                {
                    // Nothing to go back to, so the screen stays up.
                    return false;
                }

                // The first frames of the new content often stutter; keep them behind the screen.
                await NextFrame();
                await NextFrame();
                while (Cover > 0f)
                {
                    await NextFrame();
                    Cover = Mathf.MoveTowards(Cover, 0f, Delta() / FadeOutSeconds);
                }

                Finish();
                return succeeded;
            }
            catch (OperationCanceledException)
            {
                // Play mode stopped in the middle of a load.
                Cover = 0f;
                Finish();
                return false;
            }
        }
        #endregion

        #region Private Methods
        private async Task<bool> RunSteps(IReadOnlyList<LoadStep> steps)
        {
            float total = steps.Sum(step => step.Weight);
            float done = 0f;
            for (int i = 0; i < steps.Count; i++)
            {
                LoadStep step = steps[i];
                // Named before the wait, so the screen shows it while the step runs.
                Step = step.Name;
                if (i > 0)
                    await NextFrame();

                float before = done;
                try
                {
                    await step.Run(part => Advance((before + step.Weight * Mathf.Clamp01(part)) / total));
                }
                catch (Exception exception) when (!(exception is OperationCanceledException))
                {
                    Debug.LogException(exception);
                    return false;
                }

                done += step.Weight;
                Advance(done / total);
            }

            return true;
        }

        private async Task NextFrame()
        {
            await _nextFrame();
            _shownSeconds += Delta();
        }

        private float Delta() => Mathf.Min(_deltaTime(), MaxDelta);

        private void Advance(float progress) => Progress = Mathf.Max(Progress, progress);

        private void Finish()
        {
            IsLoading = false;
            Current = null;
            Step = null;
        }
        #endregion
    }
}
