using AstralDeep.UI;
using NUnit.Framework;
using UnityEngine;

namespace AstralDeep.Tests
{
    public sealed class UISceneBinderTests
    {
        // Nested so Unity does not bind it to this file, which it would refuse to add as an editor script.
        private static class Fakes
        {
            internal sealed class Consumer : MonoBehaviour, IUIConsumer
            {
                public UIRoot Ui { get; private set; }

                public void Bind(UIRoot ui) => Ui = ui;
            }
        }

        [Test]
        public void Every_consumer_under_the_roots_gets_the_ui()
        {
            var uiObject = new GameObject("ui");
            var first = new GameObject("first", typeof(Fakes.Consumer));
            var second = new GameObject("second");
            var child = new GameObject("child", typeof(Fakes.Consumer));
            child.transform.SetParent(second.transform);
            child.SetActive(false);
            try
            {
                var ui = uiObject.AddComponent<UIRoot>();

                UISceneBinder.Bind(new[] { first, second }, ui);

                Assert.AreSame(ui, first.GetComponent<Fakes.Consumer>().Ui);
                Assert.AreSame(ui, child.GetComponent<Fakes.Consumer>().Ui);
            }
            finally
            {
                Object.DestroyImmediate(uiObject);
                Object.DestroyImmediate(first);
                Object.DestroyImmediate(second);
            }
        }
    }
}
