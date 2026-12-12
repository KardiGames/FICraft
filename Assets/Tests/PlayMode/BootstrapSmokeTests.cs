using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace FICraft.PlayModeTests
{
    public sealed class BootstrapSmokeTests
    {
        [UnityTest]
        public IEnumerator SampleSceneBootsWithoutErrors()
        {
            SceneManager.LoadScene("SampleScene");
            yield return null;
            yield return null;

            GameObject root = GameObject.Find("GameRoot");
            Assert.That(root, Is.Not.Null, "GameRoot is missing from SampleScene.");
            Assert.That(root.GetComponent("GameBootstrap"), Is.Not.Null, "GameBootstrap is missing from GameRoot.");
            Assert.That(root.GetComponent("WorldView"), Is.Not.Null, "WorldView was not created at runtime.");
            Assert.That(root.GetComponent("HudOverlay"), Is.Not.Null, "HudOverlay was not created at runtime.");
            Assert.That(GameObject.Find("Ground"), Is.Not.Null, "Ground was not created at runtime.");
        }
    }
}
