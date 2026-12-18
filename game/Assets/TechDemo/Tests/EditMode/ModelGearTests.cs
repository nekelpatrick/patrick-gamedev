using NUnit.Framework;
using UnityEngine;

namespace TechDemo.Tests
{
    public class ModelGearTests
    {
        [Test]
        public void HeldProp_EachRecruit_CarriesWhatItFightsWith()
        {
            Assert.AreEqual(ModelProp.Spear, CardKindTraits.HeldProp(UnitKind.Templar));
            Assert.AreEqual(ModelProp.Shield, CardKindTraits.ArmProp(UnitKind.Templar));
            Assert.AreEqual(ModelProp.Crossbow, CardKindTraits.HeldProp(UnitKind.Crossbowman));
            Assert.AreEqual(ModelProp.None, CardKindTraits.ArmProp(UnitKind.Crossbowman));
            Assert.AreEqual(ModelProp.Pitchfork, CardKindTraits.HeldProp(UnitKind.Aldeao));
            Assert.AreEqual(ModelProp.Sword, CardKindTraits.HeldProp(UnitKind.Commander));
        }

        [Test]
        public void HeldProp_VillageWoman_CarriesWorkInBothHands()
        {
            Assert.AreEqual(ModelProp.Bucket, CardKindTraits.HeldProp(UnitKind.Aldea));
            Assert.AreEqual(ModelProp.Firewood, CardKindTraits.ArmProp(UnitKind.Aldea));
            Assert.AreNotEqual(ModelGear.Bone(CardKindTraits.HeldProp(UnitKind.Aldea)), ModelGear.Bone(CardKindTraits.ArmProp(UnitKind.Aldea)));
        }

        [Test]
        public void HeldProp_SmelterAndAnvil_CarryTheirTools()
        {
            Assert.AreEqual(ModelProp.Ladle, CardKindTraits.HeldProp(UnitKind.Fundidor));
            Assert.AreEqual(ModelProp.Maul, CardKindTraits.HeldProp(UnitKind.Bigorna));
            Assert.AreEqual(ModelProp.None, CardKindTraits.ArmProp(UnitKind.Bigorna));
            Assert.AreEqual(ModelProp.None, CardKindTraits.HeldProp(UnitKind.CaoDeFerro));
        }

        [Test]
        public void Upright_IronHound_IsTheOnlyCardThatNeverRolls()
        {
            Assert.IsTrue(CardKindTraits.Upright(UnitKind.CaoDeFerro));
            Assert.IsFalse(CardKindTraits.Upright(UnitKind.Faminto));
            Assert.IsFalse(CardKindTraits.Upright(UnitKind.Bigorna));
        }

        [Test]
        public void AttackClip_AnvilWithAMaul_SwingsItLikeAWeapon()
        {
            Assert.AreEqual(ModelLibrary.AttackClip(UnitKind.Commander), ModelLibrary.AttackClip(UnitKind.Bigorna));
            Assert.AreEqual(ModelLibrary.AttackClip(UnitKind.Wolf), ModelLibrary.AttackClip(UnitKind.Fundidor));
        }

        [Test]
        public void Bone_Shield_RidesTheLeftForearm()
        {
            Assert.AreEqual(HumanBodyBones.LeftLowerArm, ModelGear.Bone(ModelProp.Shield));
            Assert.AreEqual(HumanBodyBones.RightHand, ModelGear.Bone(ModelProp.Spear));
            Assert.AreEqual(HumanBodyBones.RightHand, ModelGear.Bone(ModelProp.Crossbow));
            Assert.AreEqual(HumanBodyBones.RightHand, ModelGear.Bone(ModelProp.Pitchfork));
        }

        [Test]
        public void Bone_Firewood_HangsFromTheLeftHand()
        {
            Assert.AreEqual(HumanBodyBones.LeftHand, ModelGear.Bone(ModelProp.Firewood));
            Assert.AreEqual(HumanBodyBones.RightHand, ModelGear.Bone(ModelProp.Bucket));
            Assert.AreEqual(HumanBodyBones.RightHand, ModelGear.Bone(ModelProp.Ladle));
            Assert.AreEqual(HumanBodyBones.RightHand, ModelGear.Bone(ModelProp.Maul));
        }

        [Test]
        public void Tilt_HangingLoads_HangPlumbAndTheMaulHeadLeadsDown()
        {
            Assert.AreEqual(0f, ModelGear.Tilt(ModelProp.Bucket));
            Assert.AreEqual(0f, ModelGear.Tilt(ModelProp.Firewood));
            Assert.AreEqual(0f, ModelGear.Tilt(ModelProp.Ladle));
            Assert.AreEqual(ModelGear.SpearLean, ModelGear.Tilt(ModelProp.Pitchfork));
            var haft = ModelGear.Lean(Vector3.up, Vector3.forward, ModelGear.Tilt(ModelProp.Maul));
            Assert.Less(haft.z, 0f);
        }

        [Test]
        public void Drop_RaisedCrossbow_SinksUnderTheBrimAndAHangingOneDoesNot()
        {
            Assert.AreEqual(0f, ModelGear.Drop(0.9f));
            Assert.AreEqual(1f, ModelGear.Drop(1.5f));
            Assert.Greater(ModelGear.Drop(1.25f), 0f);
        }

        [Test]
        public void Fitted_BuiltProps_AreFittedAndTheOldOnesAreNot()
        {
            Assert.IsTrue(ModelGear.Fitted(ModelProp.Spear));
            Assert.IsTrue(ModelGear.Fitted(ModelProp.Shield));
            Assert.IsTrue(ModelGear.Fitted(ModelProp.Crossbow));
            Assert.IsTrue(ModelGear.Fitted(ModelProp.Pitchfork));
            Assert.IsTrue(ModelGear.Fitted(ModelProp.Ladle));
            Assert.IsTrue(ModelGear.Fitted(ModelProp.Maul));
            Assert.IsTrue(ModelGear.Fitted(ModelProp.Bucket));
            Assert.IsTrue(ModelGear.Fitted(ModelProp.Firewood));
            Assert.IsFalse(ModelGear.Fitted(ModelProp.Sword));
            Assert.IsFalse(ModelGear.Fitted(ModelProp.Lantern));
            Assert.IsFalse(ModelGear.Fitted(ModelProp.None));
        }

        [Test]
        public void Grip_SlantedFace_PointsUpAlongAndFacesOut()
        {
            var along = new Vector3(0.3f, 1f, 0.1f);
            var rotation = ModelGear.Grip(along, new Vector3(1f, 0.4f, 0f));
            Assert.AreEqual(0f, Vector3.Angle(rotation * Vector3.up, along), 0.05f);
            Assert.AreEqual(90f, Vector3.Angle(rotation * Vector3.forward, along), 0.05f);
            Assert.Greater((rotation * Vector3.forward).x, 0.9f);
        }

        [Test]
        public void Grip_FaceAlongTheShaft_StillGivesAnUprightGrip()
        {
            var rotation = ModelGear.Grip(Vector3.up, Vector3.up);
            Assert.AreEqual(0f, Vector3.Angle(rotation * Vector3.up, Vector3.up), 0.05f);
            Assert.AreEqual(90f, Vector3.Angle(rotation * Vector3.forward, Vector3.up), 0.05f);
        }

        [Test]
        public void Lean_SixteenDegrees_TipsTheShaftForward()
        {
            var shaft = ModelGear.Lean(Vector3.up, Vector3.forward, ModelGear.SpearLean);
            Assert.AreEqual(ModelGear.SpearLean, Vector3.Angle(shaft, Vector3.up), 0.05f);
            Assert.Greater(shaft.z, 0f);
        }

        [Test]
        public void PropName_EveryFittedProp_HasAModelToLoad()
        {
            Assert.AreEqual("spear", ModelLibrary.PropName(ModelProp.Spear));
            Assert.AreEqual("shield", ModelLibrary.PropName(ModelProp.Shield));
            Assert.AreEqual("crossbow", ModelLibrary.PropName(ModelProp.Crossbow));
            Assert.AreEqual("pitchfork", ModelLibrary.PropName(ModelProp.Pitchfork));
            Assert.AreEqual("ladle", ModelLibrary.PropName(ModelProp.Ladle));
            Assert.AreEqual("maul", ModelLibrary.PropName(ModelProp.Maul));
            Assert.AreEqual("bucket", ModelLibrary.PropName(ModelProp.Bucket));
            Assert.AreEqual("firewood", ModelLibrary.PropName(ModelProp.Firewood));
            Assert.IsNull(ModelLibrary.PropName(ModelProp.Sword));
        }
    }
}