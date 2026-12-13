using NUnit.Framework;
using PatrickGamedev.Core.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace PatrickGamedev.Core.Tests
{
    public class SerializedFieldWriterTests
    {
        private const string DemoPrefix = "DemoSetup: ";
        private SetupFieldFixture _fixture;

        [SetUp]
        public void SetUp()
        {
            SetupLog.Reset(DemoPrefix);
            _fixture = ScriptableObject.CreateInstance<SetupFieldFixture>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_fixture != null && !AssetDatabase.Contains(_fixture))
            {
                Object.DestroyImmediate(_fixture);
            }
            TempAssetFolder.Delete();
        }

        [Test]
        public void Bool_SameValue_CountsVerifiedAndNotChanged()
        {
            using var writer = new SerializedFieldWriter(_fixture, "Fixture");
            writer.Bool("_flag", false);
            Assert.AreEqual(1, writer.Verified);
            Assert.AreEqual(0, writer.Changed);
            Assert.AreEqual(0, writer.Missing);
            Assert.AreEqual(0, SetupLog.Changes);
        }

        [Test]
        public void Float_DifferentValue_RecordsChangeAndWritesTarget()
        {
            using var writer = new SerializedFieldWriter(_fixture, "Fixture");
            writer.Float("_distance", 0.55f);
            Assert.IsTrue(writer.Apply());
            Assert.AreEqual(1, writer.Changed);
            Assert.AreEqual(1, SetupLog.Changes);
            Assert.AreEqual(0.55f, _fixture.Distance);
        }

        [Test]
        public void Float_DifferenceWithinApproximately_CountsNoChange()
        {
            using var writer = new SerializedFieldWriter(_fixture, "Fixture");
            writer.Float("_distance", 50.00001f);
            Assert.IsFalse(writer.Apply());
            Assert.AreEqual(1, writer.Verified);
            Assert.AreEqual(50f, _fixture.Distance);
        }

        [Test]
        public void Int_PropertyIsFloat_CountsMissingAndWarns()
        {
            using var writer = new SerializedFieldWriter(_fixture, "Fixture");
            LogAssert.Expect(LogType.Warning, "DemoSetup: Fixture: field _distance is Float, expected Integer");
            writer.Int("_distance", 3);
            Assert.IsFalse(writer.Apply());
            Assert.AreEqual(1, writer.Missing);
            Assert.AreEqual(0, writer.Verified);
            Assert.AreEqual(1, SetupLog.Warnings);
            Assert.AreEqual(50f, _fixture.Distance);
        }

        [Test]
        public void Bool_FieldNotFound_CountsMissingAndWarns()
        {
            using var writer = new SerializedFieldWriter(_fixture, "Fixture");
            LogAssert.Expect(LogType.Warning, "DemoSetup: Fixture: field _absent not found");
            writer.Bool("_absent", true);
            Assert.AreEqual(1, writer.Missing);
            Assert.AreEqual(1, SetupLog.Warnings);
        }

        [Test]
        public void Int_EnumField_WritesUnderlyingValue()
        {
            using var writer = new SerializedFieldWriter(_fixture, "Fixture");
            writer.Int("_filter", (int)FilterMode.Trilinear);
            Assert.IsTrue(writer.Apply());
            Assert.AreEqual(FilterMode.Trilinear, _fixture.Filter);
        }

        [Test]
        public void Long_ValueBeyondIntRange_WritesFullValue()
        {
            using var writer = new SerializedFieldWriter(_fixture, "Fixture");
            writer.Long("_id", 5000000000L);
            Assert.IsTrue(writer.Apply());
            Assert.AreEqual(5000000000L, _fixture.Id);
        }

        [Test]
        public void Color_DifferentValue_WritesTarget()
        {
            var tint = new Color(0.25f, 0.5f, 0.75f, 1f);
            using var writer = new SerializedFieldWriter(_fixture, "Fixture");
            writer.Color("_tint", tint);
            Assert.IsTrue(writer.Apply());
            Assert.AreEqual(tint, _fixture.Tint);
        }

        [Test]
        public void String_NullOnEmptyField_CountsNoChange()
        {
            using var writer = new SerializedFieldWriter(_fixture, "Fixture");
            writer.String("_label", null);
            Assert.IsFalse(writer.Apply());
            Assert.AreEqual(1, writer.Verified);
            Assert.AreEqual(string.Empty, _fixture.Label);
        }

        [Test]
        public void ObjectReference_DifferentObject_WritesReference()
        {
            var other = ScriptableObject.CreateInstance<SetupFieldFixture>();
            try
            {
                using var writer = new SerializedFieldWriter(_fixture, "Fixture");
                writer.ObjectReference("_link", other);
                Assert.IsTrue(writer.Apply());
                Assert.AreSame(other, _fixture.Link);
            }
            finally
            {
                Object.DestroyImmediate(other);
            }
        }

        [Test]
        public void ObjectReference_UnsavedObjectOnAnAsset_ThrowsAndLeavesTheField()
        {
            SaveFixture();
            var other = ScriptableObject.CreateInstance<SetupFieldFixture>();
            try
            {
                using var writer = new SerializedFieldWriter(_fixture, "Fixture");
                Assert.Throws<System.ArgumentException>(() => writer.ObjectReference("_link", other));
                Assert.AreEqual(0, writer.Changed);
                Assert.IsFalse(writer.Apply());
                Assert.IsNull(_fixture.Link);
            }
            finally
            {
                Object.DestroyImmediate(other);
            }
        }

        [Test]
        public void ChangeLines_DemoPipelineValues_MatchDemoFormat()
        {
            using var writer = new SerializedFieldWriter(_fixture, "UniversalRP");
            LogAssert.Expect(LogType.Log, "DemoSetup: UniversalRP._split (0.000, 0.000) -> (0.400, 0.640)");
            LogAssert.Expect(LogType.Log, "DemoSetup: UniversalRP._distance 50 -> 70");
            LogAssert.Expect(LogType.Log, "DemoSetup: UniversalRP: verified 2 fields, changed 2, missing 0");
            writer.Vector2("_split", new Vector2(0.4f, 0.64f));
            writer.Float("_distance", 70f);
            Assert.IsTrue(writer.Apply());
            Assert.AreEqual(new Vector2(0.4f, 0.64f), _fixture.Split);
        }

        [Test]
        public void Apply_NothingChanged_ReturnsFalseAndLeavesAssetClean()
        {
            SaveFixture();
            using var writer = new SerializedFieldWriter(_fixture, "Fixture");
            writer.Bool("_flag", false);
            writer.Float("_distance", 50f);
            Assert.IsFalse(writer.Apply());
            Assert.IsFalse(EditorUtility.IsDirty(_fixture));
        }

        [Test]
        public void Apply_FieldChanged_ReturnsTrueAndMarksAssetDirty()
        {
            SaveFixture();
            using var writer = new SerializedFieldWriter(_fixture, "Fixture");
            writer.Bool("_flag", true);
            Assert.IsTrue(writer.Apply());
            Assert.IsTrue(EditorUtility.IsDirty(_fixture));
            Assert.IsTrue(_fixture.Flag);
        }

        [Test]
        public void Apply_SecondTimeWithoutNewChanges_ReturnsFalse()
        {
            using var writer = new SerializedFieldWriter(_fixture, "Fixture");
            writer.Float("_distance", 0.55f);
            Assert.IsTrue(writer.Apply());
            Assert.IsFalse(writer.Apply(), "a second Apply with nothing new still reported a change");
            writer.Int("_count", 3);
            Assert.IsTrue(writer.Apply());
            Assert.AreEqual(2, writer.Changed);
            Assert.AreEqual(3, _fixture.Count);
        }

        [Test]
        public void Dispose_Twice_DoesNotThrowAndMarksTheWriter()
        {
            var writer = new SerializedFieldWriter(_fixture, "Fixture");
            writer.Dispose();
            writer.Dispose();
            Assert.IsTrue(writer.IsDisposed);
        }

        [Test]
        public void Setters_AfterDispose_ThrowObjectDisposed()
        {
            var writer = new SerializedFieldWriter(_fixture, "Fixture");
            writer.Dispose();
            Assert.Throws<System.ObjectDisposedException>(() => writer.Bool("_flag", true));
            Assert.Throws<System.ObjectDisposedException>(() => writer.ObjectReference("_link", null));
            Assert.Throws<System.ObjectDisposedException>(() => writer.Apply());
            Assert.IsFalse(_fixture.Flag);
        }

        [Test]
        public void Dispose_WithUnappliedChange_WarnsAndLeavesTheTarget()
        {
            var writer = new SerializedFieldWriter(_fixture, "Fixture");
            writer.Float("_distance", 0.55f);
            LogAssert.Expect(LogType.Warning, "DemoSetup: Fixture: disposed with 1 changes not applied");
            writer.Dispose();
            Assert.AreEqual(50f, _fixture.Distance);
            Assert.AreEqual(1, SetupLog.Warnings);
        }

        [Test]
        public void Dispose_AfterApply_WarnsNothing()
        {
            var writer = new SerializedFieldWriter(_fixture, "Fixture");
            writer.Float("_distance", 0.55f);
            Assert.IsTrue(writer.Apply());
            writer.Dispose();
            Assert.AreEqual(0, SetupLog.Warnings);
            Assert.AreEqual(0.55f, _fixture.Distance);
        }

        private void SaveFixture()
        {
            TempAssetFolder.Recreate();
            AssetDatabase.CreateAsset(_fixture, TempAssetFolder.Root + "/Fixture.asset");
            EditorUtility.ClearDirty(_fixture);
        }

        [Test]
        public void Float_TargetChangedThroughAnotherSerializedObject_WritesOverTheNewValue()
        {
            using var writer = new SerializedFieldWriter(_fixture, "Fixture");
            writer.Float("_distance", 50f);
            writer.Apply();
            using (var other = new SerializedObject(_fixture))
            {
                other.FindProperty("_distance").floatValue = 10f;
                other.ApplyModifiedPropertiesWithoutUndo();
            }
            var before = SetupLog.Changes;
            writer.Float("_distance", 50f);
            writer.Apply();
            Assert.AreEqual(50f, _fixture.Distance, "the writer compared against its stale copy and skipped the fix");
            Assert.AreEqual(before + 1, SetupLog.Changes);
        }
    }
}
