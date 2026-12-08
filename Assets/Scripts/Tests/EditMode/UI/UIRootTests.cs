using AstralDeep.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace AstralDeep.Tests
{
    public sealed class UIRootTests
    {
        private GameObject _root;
        private GameObject _windowPrefab;
        private GameObject _modalPrefab;
        private GameObject _blocker;
        private UIViewRegistry _registry;
        private UIRoot _ui;

        [SetUp]
        public void SetUp()
        {
            _windowPrefab = new GameObject("window", typeof(RectTransform), typeof(TestViews.Window));
            _modalPrefab = new GameObject("modal", typeof(RectTransform), typeof(TestViews.Modal));
            _registry = ScriptableObject.CreateInstance<UIViewRegistry>();
            var registry = new SerializedObject(_registry);
            SerializedProperty entries = registry.FindProperty("_entries");
            entries.arraySize = 2;
            entries.GetArrayElementAtIndex(0).FindPropertyRelative("_prefab").objectReferenceValue = _windowPrefab.GetComponent<UIView>();
            entries.GetArrayElementAtIndex(1).FindPropertyRelative("_prefab").objectReferenceValue = _modalPrefab.GetComponent<UIView>();
            entries.GetArrayElementAtIndex(1).FindPropertyRelative("_destroyOnClose").boolValue = true;
            registry.ApplyModifiedPropertiesWithoutUndo();

            _root = new GameObject("ui");
            _ui = _root.AddComponent<UIRoot>();
            _blocker = new GameObject("blocker", typeof(RectTransform));
            _blocker.transform.SetParent(_root.transform);
            _blocker.SetActive(false);
            var ui = new SerializedObject(_ui);
            ui.FindProperty("_registry").objectReferenceValue = _registry;
            foreach (string layer in new[] { "_pageLayer", "_windowLayer", "_modalLayer", "_popupLayer" })
            {
                var go = new GameObject(layer, typeof(RectTransform));
                go.transform.SetParent(_root.transform);
                ui.FindProperty(layer).objectReferenceValue = go.transform;
            }
            ui.FindProperty("_modalBlocker").objectReferenceValue = _blocker;
            ui.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            Object.DestroyImmediate(_windowPrefab);
            Object.DestroyImmediate(_modalPrefab);
            Object.DestroyImmediate(_registry);
        }

        [Test]
        public void Open_reuses_the_instance_and_closes_with_its_owner()
        {
            TestViews.Window first = _ui.Open<TestViews.Window>(1, this);
            first.Close();
            TestViews.Window second = _ui.Open<TestViews.Window>(2, this);

            Assert.AreSame(first, second);
            Assert.AreEqual(2, second.Data);

            _ui.CloseOwnedBy(this);
            Assert.IsFalse(_ui.IsOpen<TestViews.Window>());
        }

        [Test]
        public void A_modal_blocks_until_it_is_dismissed_and_is_destroyed_when_asked()
        {
            TestViews.Modal modal = _ui.Open<TestViews.Modal>();
            Assert.IsTrue(_blocker.activeSelf);

            Assert.IsTrue(_ui.TryConsumeBack());

            Assert.IsFalse(_blocker.activeSelf);
            Assert.IsTrue(modal == null, "destroyOnClose");
            Assert.IsFalse(_ui.TryConsumeBack());
        }
    }
}
