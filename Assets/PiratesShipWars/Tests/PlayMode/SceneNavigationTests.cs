using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using PSW.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace PSW.Tests.PlayMode
{
    public sealed class SceneNavigationTests
    {
        [UnityTest]
        public IEnumerator Navigation_WhenRepeated_LoadsFreshScenesAndAcceptsOneClickPerTransition()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu", LoadSceneMode.Single);
            yield return null;

            for (int visit = 0; visit < 2; visit++)
            {
                yield return ClickAndWaitForScene("Battle");
                yield return ClickAndWaitForScene("MainMenu");
            }
        }

        private static IEnumerator ClickAndWaitForScene(string destination)
        {
            Scene previous = SceneManager.GetActiveScene();
            EventSystem[] systems = Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None);
            Assert.That(systems, Has.Length.EqualTo(1));
            Assert.That(systems[0].currentInputModule, Is.InstanceOf<InputSystemUIInputModule>());

            SceneNavigationButton[] controls =
                Object.FindObjectsByType<SceneNavigationButton>(FindObjectsSortMode.None);
            Assert.That(controls, Has.Length.EqualTo(1));
            Button button = controls[0].GetComponent<Button>();
            Assert.That(button.IsInteractable(), Is.True);
            Assert.That(Object.FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None),
                Is.Empty, "Use TextMeshPro for all UI labels.");
            Assert.That(button.GetComponentInChildren<TextMeshProUGUI>(), Is.Not.Null);
            foreach (TMP_Text label in Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None))
            {
                label.ForceMeshUpdate();
                Assert.That(label.text, Is.Not.Empty, label.name);
                Assert.That(label.isTextOverflowing, Is.False, label.text);
                Assert.That(label.textInfo.lineCount, Is.EqualTo(label.text.Split('\n').Length), label.text);
                Assert.That(label.font.HasCharacters(label.text.Replace("\n", ""), out uint[] missing, true), Is.True,
                    "Missing glyphs in " + label.text);
            }

            RectTransform rect = (RectTransform)button.transform;
            PointerEventData pointer = new PointerEventData(systems[0])
            {
                position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center))
            };
            List<RaycastResult> hits = new List<RaycastResult>();
            systems[0].RaycastAll(pointer, hits);
            Assert.That(hits, Is.Not.Empty);
            GameObject target = ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject);
            Assert.That(target, Is.EqualTo(button.gameObject));

            ExecuteEvents.Execute(target, pointer, ExecuteEvents.pointerClickHandler);
            Assert.That(button.IsInteractable(), Is.False);
            ExecuteEvents.Execute(target, pointer, ExecuteEvents.pointerClickHandler);

            double deadline = Time.realtimeSinceStartupAsDouble + 15;
            while (SceneManager.GetActiveScene() == previous && Time.realtimeSinceStartupAsDouble < deadline)
            {
                yield return null;
            }

            yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(destination));
            Assert.That(previous.isLoaded, Is.False);
            Assert.That(button == null, Is.True);
        }
    }
}
