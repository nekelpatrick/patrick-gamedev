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
            Assert.AreEqual(ModelProp.None, CardKindTraits.HeldProp(UnitKind.Aldea));
            Assert.AreEqual(ModelProp.Sword, CardKindTraits.HeldProp(UnitKind.Commander));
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
        public void Fitted_BuiltProps_AreFittedAndTheOldOnesAreNot()
        {
            Assert.IsTrue(ModelGear.Fitted(ModelProp.Spear));
            Assert.IsTrue(ModelGear.Fitted(ModelProp.Shield));
            Assert.IsTrue(ModelGear.Fitted(ModelProp.Crossbow));
            Assert.IsTrue(ModelGear.Fitted(ModelProp.Pitchfork));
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
            Assert.IsNull(ModelLibrary.PropName(ModelProp.Sword));
        }
    }
}