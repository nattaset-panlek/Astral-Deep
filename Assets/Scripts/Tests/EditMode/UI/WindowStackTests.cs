using System.Collections.Generic;
using AstralDeep.UI;
using NUnit.Framework;
using UnityEngine;

namespace AstralDeep.Tests
{
    public sealed class WindowStackTests
    {
        private readonly List<GameObject> _objects = new List<GameObject>();
        private WindowStack _stack;

        [SetUp]
        public void SetUp() => _stack = new WindowStack();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in _objects)
                Object.DestroyImmediate(go);
            _objects.Clear();
        }

        [Test]
        public void A_view_initializes_once_and_gets_its_data()
        {
            TestViews.Window window = Create<TestViews.Window>();

            window.Open(1);
            window.Close();
            window.Open(2);

            Assert.IsTrue(window.IsOpen);
            Assert.AreEqual(2, window.Data);
            Assert.AreEqual(1, window.Initialized);
        }

        [Test]
        public void The_focused_view_is_on_top_and_closing_it_uncovers_the_one_below()
        {
            TestViews.Window first = Open<TestViews.Window>(0);
            TestViews.Window second = Open<TestViews.Window>(0);
            Assert.AreSame(second, _stack.Top);

            _stack.Focus(first);
            Assert.AreSame(first, _stack.Top);

            first.Close();
            _stack.Remove(first);
            Assert.AreSame(second, _stack.Top);
        }

        [Test]
        public void Opening_a_page_closes_the_other_page_only()
        {
            TestViews.Window window = Open<TestViews.Window>(0);
            TestViews.Page first = Open<TestViews.Page>();
            TestViews.Page second = Open<TestViews.Page>();

            Assert.IsFalse(first.IsOpen);
            Assert.IsTrue(second.IsOpen);
            Assert.IsTrue(window.IsOpen);
        }

        [Test]
        public void Back_closes_the_modal_but_not_windows()
        {
            TestViews.Window window = Open<TestViews.Window>(0);
            TestViews.Modal modal = Open<TestViews.Modal>();
            _stack.Focus(window);

            Assert.IsTrue(_stack.TryConsumeBack());
            Assert.IsFalse(modal.IsOpen);
            Assert.IsTrue(window.IsOpen);

            Assert.IsFalse(_stack.TryConsumeBack(), "Esc stays with the mode while only windows are open");
        }

        [Test]
        public void Closing_by_owner_leaves_other_views_open()
        {
            var owner = new object();
            TestViews.Window owned = Open<TestViews.Window>(0);
            TestViews.Window shared = Open<TestViews.Window>(0);
            owned.GetType().GetProperty(nameof(UIView.Owner)).SetValue(owned, owner);

            _stack.CloseOwnedBy(owner);

            Assert.IsFalse(owned.IsOpen);
            Assert.IsTrue(shared.IsOpen);
        }

        private T Create<T>() where T : UIView
        {
            var go = new GameObject(typeof(T).Name);
            go.SetActive(false);
            _objects.Add(go);
            return go.AddComponent<T>();
        }

        private T Open<T>(object data = null) where T : UIView
        {
            T view = Create<T>();
            view.Open(data);
            _stack.Focus(view);
            return view;
        }
    }
}
