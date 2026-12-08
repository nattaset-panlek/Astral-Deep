using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AstralDeep.Core
{
    /// <summary>One piece of loading work. Weight is its share of the bar, relative to the other steps.</summary>
    public sealed class LoadStep
    {
        /// <summary>Custom work; <paramref name="weight"/> must be above zero.</summary>
        public LoadStep(string name, float weight, Func<Action<float>, Task> run)
        {
            if (!(weight > 0f))
                throw new ArgumentOutOfRangeException(nameof(weight), weight, "A step needs a weight above zero.");

            Name = name;
            Weight = weight;
            Run = run ?? throw new ArgumentNullException(nameof(run));
        }

        /// <summary>Shown on the loading screen while the step runs.</summary>
        public string Name { get; }

        /// <summary>Share of the progress bar, relative to the other steps.</summary>
        public float Weight { get; }

        /// <summary>Does the work; the argument reports 0..1 for this step.</summary>
        public Func<Action<float>, Task> Run { get; }

        /// <summary>Work on the main thread.</summary>
        public static LoadStep Do(string name, float weight, Action work) =>
            new LoadStep(name, weight, _ =>
            {
                work();
                return Task.CompletedTask;
            });

        /// <summary>Work on a thread pool thread; it must not call the Unity API.</summary>
        public static LoadStep Background(string name, float weight, Action work) =>
            new LoadStep(name, weight, _ => Task.Run(work));

        /// <summary>Loads a scene on top of the current ones.</summary>
        public static LoadStep AddScene(string sceneName, float weight) =>
            new LoadStep($"Load {sceneName}", weight,
                report => Wait(SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive), sceneName, report));

        /// <summary>Unloads a scene added by <see cref="AddScene"/>.</summary>
        public static LoadStep RemoveScene(string sceneName, float weight) =>
            new LoadStep($"Unload {sceneName}", weight,
                report => Wait(SceneManager.UnloadSceneAsync(sceneName), sceneName, report));

        private static async Task Wait(AsyncOperation operation, string sceneName, Action<float> report)
        {
            if (operation == null)
                throw new InvalidOperationException($"The operation on scene '{sceneName}' did not start; check the name and the build list.");

            while (!operation.isDone)
            {
                // Unity holds progress at 0.9 until the scene activates.
                report(operation.progress / 0.9f);
                await Awaitable.NextFrameAsync(Application.exitCancellationToken);
            }
        }
    }
}
