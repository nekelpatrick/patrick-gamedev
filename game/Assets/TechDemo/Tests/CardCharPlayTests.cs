using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace TechDemo.Tests
{
    public class CardCharPlayTests
    {
        private const float Margin = 0.5f;

        private readonly List<GameObject> _made = new List<GameObject>();
        private bool _ownsSystem;

        [SetUp]
        public void NeedNoOtherCardSystem()
        {
            if (CardSystem.Current != null)
            {
                Assert.Ignore("a card system from a loaded scene is alive, its pieces would mix with the probe");
            }
        }

        [UnityTearDown]
        public IEnumerator RemoveTheProbe()
        {
            for (var i = 0; i < _made.Count; i++)
            {
                if (_made[i] != null)
                {
                    Object.Destroy(_made[i]);
                }
            }
            _made.Clear();
            if (_ownsSystem && CardSystem.Current != null)
            {
                Object.Destroy(CardSystem.Current.gameObject);
            }
            _ownsSystem = false;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Char_KilledEnemy_LeavesNoCardMeshAfterItsCrumbleTime()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Assert.Ignore("no graphics device, the char card cannot read its art back");
            }
            _ownsSystem = true;
            var host = new GameObject("Char Probe");
            _made.Add(host);
            var actor = host.AddComponent<CardActor>();
            actor.Setup(UnitKind.Enferrujado, null);
            for (var i = 0; i < 10; i++)
            {
                yield return null;
            }
            var system = CardSystem.Current;
            Assert.IsNotNull(system.Assets(UnitKind.Enferrujado).CharMaterial, "the rust enemy has no char card, its death would fall back to shards");
            var card = host.transform.Find("Card").GetComponent<MeshRenderer>();
            int burning = system.CharPieces;
            actor.PlayDeath(new Vector3(4f, 3f, 0f), true);
            yield return null;
            Assert.AreEqual(burning + 1, system.CharPieces, "the death did not throw one burning card");
            Assert.GreaterOrEqual(system.ShownPieces, 1, "the burning card is not drawn");
            Assert.IsFalse(card.enabled, "the living card still shows after the death");
            yield return new WaitForSeconds(system.CharCrumbleSeconds + Margin);
            Assert.AreEqual(0, system.ShownPieces, "a card mesh is still drawn after the crumble time");
            Assert.IsFalse(card.enabled, "the living card came back after the crumble");
        }
    }
}
