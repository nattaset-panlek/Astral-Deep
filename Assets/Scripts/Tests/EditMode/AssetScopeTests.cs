using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using AstralDeep.Core;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AstralDeep.Tests
{
    /// <summary>Everything an <see cref="AssetScope"/> loads must be given back.</summary>
    public sealed class AssetScopeTests
    {
        private FakeProvider _provider;

        [SetUp]
        public void SetUp() => _provider = new FakeProvider();

        [TearDown]
        public void TearDown() => _provider.DestroyAssets();

        [Test]
        public void Dispose_releases_everything_once()
        {
            var scope = new AssetScope(_provider);
            Done(scope.LoadAsync<Texture2D>("a"));
            Done(scope.LoadAsync<Texture2D>("a"));
            Assert.AreEqual(2, scope.Count);

            scope.Dispose();
            scope.Dispose();

            Assert.AreEqual(2, _provider.Released);
            Assert.AreEqual(0, scope.Count);
        }

        [Test]
        public void Disposing_the_parent_disposes_the_children()
        {
            var scene = new AssetScope(_provider);
            AssetScope station = scene.CreateChild();
            Done(station.LoadAsync<Texture2D>("part"));
            Assert.AreEqual(1, scene.Count);

            scene.Dispose();

            Assert.AreEqual(1, _provider.Released);
            Assert.Throws<ObjectDisposedException>(() => Done(station.LoadAsync<Texture2D>("late")));
        }

        [Test]
        public void A_child_that_closes_first_is_not_released_again()
        {
            var scene = new AssetScope(_provider);
            AssetScope station = scene.CreateChild();
            Done(station.LoadAsync<Texture2D>("part"));

            station.Dispose();
            scene.Dispose();

            Assert.AreEqual(1, _provider.Released);
        }

        [Test]
        public void A_load_that_finishes_after_dispose_is_released_and_cancelled()
        {
            var gate = new TaskCompletionSource<bool>();
            _provider.Gate = gate.Task;
            var scope = new AssetScope(_provider);
            Task<Texture2D> load = scope.LoadAsync<Texture2D>("slow");

            scope.Dispose();
            gate.SetResult(true);

            Assert.Catch<OperationCanceledException>(() => load.GetAwaiter().GetResult());
            Assert.AreEqual(1, _provider.Released);
            Assert.AreEqual(0, scope.Count);
        }

        [Test]
        public void A_failed_load_reaches_the_caller_and_holds_nothing()
        {
            _provider.Fails = true;
            var scope = new AssetScope(_provider);

            Assert.Throws<InvalidOperationException>(() => Done(scope.LoadAsync<Texture2D>("missing")));
            Assert.AreEqual(0, scope.Count);
        }

        [Test]
        public void Only_the_provider_calls_Addressables()
        {
            var forbidden = new Regex(@"\bAddressables\.\w|\.LoadAssetAsync\b|\.InstantiateAsync\b");
            string[] offenders = Directory
                .GetFiles(Path.Combine(Application.dataPath, "Scripts"), "*.cs", SearchOption.AllDirectories)
                .Where(path => !path.EndsWith("AddressablesProvider.cs") && !path.EndsWith("AssetScopeTests.cs"))
                .Where(path => forbidden.IsMatch(File.ReadAllText(path)))
                .ToArray();

            Assert.IsEmpty(offenders, "Load through AssetScope, so it gets released: " + string.Join(", ", offenders));
        }

        private static T Done<T>(Task<T> task) => task.GetAwaiter().GetResult();

        private sealed class FakeProvider : IAssetProvider
        {
            private readonly List<Object> _assets = new List<Object>();

            public int Released;
            public bool Fails;
            public Task Gate = Task.CompletedTask;

            public async Task<(T Asset, Action Release)> LoadAsync<T>(object key) where T : Object
            {
                await Gate;
                if (Fails)
                    throw new InvalidOperationException("no such asset");

                var asset = new Texture2D(1, 1);
                _assets.Add(asset);
                return (asset as T, () => Released++);
            }

            public void DestroyAssets() => _assets.ForEach(Object.DestroyImmediate);
        }
    }
}
