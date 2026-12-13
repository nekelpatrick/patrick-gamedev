using NUnit.Framework;

namespace TechDemo.Tests
{
    public class CardPieceLandingTests
    {
        [Test]
        public void Lands_RestingLowAfterTheFlight_Lands()
        {
            Assert.IsTrue(CardPiece.Lands(0.5f, 0.2f, 0f));
        }

        [Test]
        public void Lands_StruckBodyStillRisingNearTheGround_DoesNotLand()
        {
            Assert.IsFalse(CardPiece.Lands(0.5f, 0.3f, 2.5f));
        }

        [Test]
        public void Lands_RightAfterAHitBeforePhysicsMovesIt_DoesNotLand()
        {
            Assert.IsFalse(CardPiece.Lands(0.05f, 0.2f, 0f));
        }

        [Test]
        public void Lands_StillFallingFast_DoesNotLandYet()
        {
            Assert.IsFalse(CardPiece.Lands(0.5f, 0.3f, -3f));
        }

        [Test]
        public void Lands_HighAboveTheGround_DoesNotLand()
        {
            Assert.IsFalse(CardPiece.Lands(0.5f, 1.2f, 0f));
        }
    }
}
