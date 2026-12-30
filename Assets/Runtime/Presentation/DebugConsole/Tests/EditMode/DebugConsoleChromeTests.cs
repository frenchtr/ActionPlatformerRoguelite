using System.Reflection;
using NUnit.Framework;
using QFSW.QC;
using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Style;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole.Tests.EditMode
{
    public sealed class DebugConsoleChromeTests
    {
        private const string PrefabPath = "Assets/Runtime/Content/DebugConsole/Debug Console.prefab";

        private const string ApplicationPath = "Assets/Runtime/Content/Application/Resources/Application.prefab";

        private const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        private const string SquarePath = "Assets/Runtime/Content/UI/Square.png";

        [Test]
        public void Variant_UsesTheDialogChrome()
        {
            var root = Load(PrefabPath);
            var console = root.GetComponent<QuantumConsole>();
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

            Assert.That(console.Theme.Font, Is.EqualTo(font));
            Assert.That(console.Theme.PanelColor, Is.EqualTo(DialogChromePalette.Panel));
            Assert.That(console.Theme.CommandLogColor, Is.EqualTo(DialogChromePalette.Ink));
            Assert.That(console.Theme.SuggestionColor, Is.EqualTo(DialogChromePalette.InkDim));
            Assert.That(console.Theme.SelectedSuggestionColor, Is.EqualTo(DialogChromePalette.Ember));

            var dim = Find(root.transform, "Dim").GetComponent<Image>();
            var rim = Find(root.transform, "EmberRim").GetComponent<Image>();
            Assert.That(dim.color, Is.EqualTo(DialogChromePalette.Dimmer));
            Assert.That(rim.color, Is.EqualTo(DialogChromePalette.Ember));
            Assert.That(rim.rectTransform.sizeDelta.y, Is.EqualTo(3f));

            var panels = Panels(console);
            Assert.That(System.Array.IndexOf(panels, dim), Is.LessThan(0));
            Assert.That(System.Array.IndexOf(panels, rim), Is.LessThan(0));

            var submit = Find(root.transform, "Submit").GetComponent<Button>();
            Assert.That(submit.colors.normalColor, Is.EqualTo(DialogChromePalette.Option));
            Assert.That(submit.GetComponentInChildren<TMP_Text>(true).color, Is.EqualTo(DialogChromePalette.Ink));

            var log = (TMP_Text)typeof(QuantumConsole)
                .GetField("_consoleLogText", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(console);
            Assert.That(log.fontSize, Is.EqualTo(UiTypeScale.Body));
            Assert.That(log.font, Is.EqualTo(font));
            Assert.That(log.color, Is.EqualTo(Color.white));

            var square = AssetDatabase.LoadAssetAtPath<Sprite>(SquarePath);
            var panel = Panels(console)[0];
            Assert.That(panel.sprite, Is.EqualTo(square));
            Assert.That(panel.type, Is.EqualTo(Image.Type.Simple));

            var container = (RectTransform)typeof(QuantumConsole)
                .GetField("_containerRect", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(console);
            Assert.That(container.name, Is.EqualTo("ConsoleRect"));

            var blur = FindBlur(console);
            Assert.That(blur, Is.Not.Null);
            Assert.That(blur.enabled, Is.False);
        }

        [Test]
        public void ApplicationSpawnsTheStyledConsole()
        {
            var application = Load(ApplicationPath);
            var host = application.GetComponent<DebugConsoleHost>();
            var prefab = new SerializedObject(host).FindProperty("quantumConsolePrefab").objectReferenceValue as GameObject;
            Assert.That(prefab, Is.Not.Null);
            Assert.That(prefab.name, Is.EqualTo("Debug Console"));

            var spawn = new GameObject("debug-console-spawn");
            spawn.SetActive(false);
            try
            {
                var instance = Object.Instantiate(prefab, spawn.transform);
                var console = instance.GetComponent<QuantumConsole>();
                var square = AssetDatabase.LoadAssetAtPath<Sprite>(SquarePath);
                Assert.That(console.Theme.CommandLogColor, Is.EqualTo(DialogChromePalette.Ink));
                Assert.That(Panels(console)[0].sprite, Is.EqualTo(square));
                Assert.That(Panels(console)[0].color, Is.EqualTo(DialogChromePalette.Panel));
            }
            finally
            {
                Object.DestroyImmediate(spawn);
            }
        }

        [Test]
        public void ApplyTheme_LeavesTheRimAndPaintsThePanel()
        {
            var prefab = Load(PrefabPath);
            var spawn = new GameObject("debug-console-chrome");
            spawn.SetActive(false);
            try
            {
                var instance = Object.Instantiate(prefab, spawn.transform);
                var console = instance.GetComponent<QuantumConsole>();
                console.ApplyTheme(console.Theme, forceRefresh: true);

                var rim = Find(instance.transform, "EmberRim").GetComponent<Image>();
                Assert.That(rim.color, Is.EqualTo(DialogChromePalette.Ember));
                Assert.That(Panels(console)[0].color, Is.EqualTo(DialogChromePalette.Panel));
            }
            finally
            {
                Object.DestroyImmediate(spawn);
            }
        }

        private static MonoBehaviour FindBlur(QuantumConsole console)
        {
            foreach (var behaviour in console.GetComponents<MonoBehaviour>())
            {
                if (behaviour != null && behaviour.GetType().Name == "BlurShaderController")
                {
                    return behaviour;
                }
            }

            return null;
        }

        private static Image[] Panels(QuantumConsole console)
        {
            return (Image[])typeof(QuantumConsole)
                .GetField("_panels", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(console);
        }

        private static GameObject Load(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.That(prefab, Is.Not.Null, path);
            return prefab;
        }

        private static Transform Find(Transform root, string name)
        {
            var found = FindOrNull(root, name);
            Assert.That(found, Is.Not.Null, "Missing " + name);
            return found;
        }

        private static Transform FindOrNull(Transform root, string name)
        {
            if (root.name == name)
            {
                return root;
            }

            for (var i = 0; i < root.childCount; i++)
            {
                var found = FindOrNull(root.GetChild(i), name);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }
    }
}
