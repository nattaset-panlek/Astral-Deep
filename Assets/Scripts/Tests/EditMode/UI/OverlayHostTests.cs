using System;
using AstralDeep.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AstralDeep.Tests
{
    public sealed class OverlayHostTests
    {
        private GameObject _root;
        private GameObject _prefab;
        private Transform _content;
        private Transform _loading;
        private OverlayHost _host;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("overlay");
            _content = new GameObject("content", typeof(RectTransform)).transform;
            _content.SetParent(_root.transform);
            _loading = new GameObject("loading", typeof(RectTransform)).transform;
            _loading.SetParent(_content);
            _prefab = new GameObject("prefab", typeof(RectTransform));
            _host = _root.AddComponent<OverlayHost>();
            var host = new SerializedObject(_host);
            host.FindProperty("_content").objectReferenceValue = _content;
            host.FindProperty("_alwaysOnTop").objectReferenceValue = _loading;
            host.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            Object.DestroyImmediate(_prefab);
        }

        [Test]
        public void Higher_priority_is_drawn_above_and_loading_stays_on_top()
        {
            Show(1);
            Show(5);
            Show(3);

            Assert.AreEqual("1", _content.GetChild(0).name);
            Assert.AreEqual("3", _content.GetChild(1).name);
            Assert.AreEqual("5", _content.GetChild(2).name);
            Assert.AreSame(_loading, _content.GetChild(3));
            Assert.IsTrue(_host.Contains(_content.GetChild(0)));
            Assert.IsFalse(_host.Contains(_prefab.transform));
        }

        [Test]
        public void Dispose_removes_only_its_own_overlay_and_is_safe_twice()
        {
            IDisposable first = Show(1);
            Show(2);

            first.Dispose();
            first.Dispose();

            Assert.AreEqual(2, _content.childCount);
            Assert.AreEqual("2", _content.GetChild(0).name);
        }

        private IDisposable Show(int priority)
        {
            _prefab.name = priority.ToString();
            IDisposable handle = _host.Show(_prefab, priority);
            // The instance is the only new child still carrying the "(Clone)" suffix.
            foreach (Transform child in _content)
                child.name = child.name.Replace("(Clone)", string.Empty);
            return handle;
        }
    }
}
