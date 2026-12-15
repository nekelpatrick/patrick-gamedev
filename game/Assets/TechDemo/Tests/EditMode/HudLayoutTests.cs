using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace TechDemo.Tests
{
    public sealed class HudLayoutTests
    {
        private static readonly Rect View = new Rect(0f, 0f, 1920f, 1080f);
        private static readonly Rect Bounds = new Rect(90f, 120f, 1740f, 770f);
        private static readonly Vector2 Center = new Vector2(960f, 540f);

        [Test]
        public void EdgeMarker_TargetInsideTheView_CountsAsSeen()
        {
            Assert.IsTrue(EdgeMarkerMath.InView(new Vector3(900f, 600f, 20f), View));
            Assert.IsFalse(EdgeMarkerMath.InView(new Vector3(2100f, 600f, 20f), View));
            Assert.IsFalse(EdgeMarkerMath.InView(new Vector3(900f, 600f, -5f), View), "a point behind the camera counts as seen");
        }

        [Test]
        public void EdgeMarker_CommanderAtTheMouth_CountsAsArrived()
        {
            Assert.IsTrue(EdgeMarkerMath.Arrived(0f));
            Assert.IsTrue(EdgeMarkerMath.Arrived(2.4f));
            Assert.IsFalse(EdgeMarkerMath.Arrived(3f));
            Assert.IsFalse(EdgeMarkerMath.Arrived(15f));
        }

        [Test]
        public void EdgeMarker_TargetPastTheRightEdge_SitsOnTheRightBound()
        {
            var direction = EdgeMarkerMath.Direction(new Vector3(3000f, 540f, 10f), Center);
            var at = EdgeMarkerMath.Clamp(Center, direction, Bounds);
            Assert.AreEqual(Bounds.xMax, at.x, 0.01f);
            Assert.AreEqual(540f, at.y, 0.01f);
            Assert.AreEqual(0f, EdgeMarkerMath.Angle(direction), 0.01f);
        }

        [Test]
        public void EdgeMarker_TargetBehindTheCamera_PointsTheOtherWay()
        {
            var direction = EdgeMarkerMath.Direction(new Vector3(1500f, 540f, -10f), Center);
            Assert.Less(direction.x, -0.99f);
        }

        [Test]
        public void EdgeMarker_AnyDirection_StaysOnTheBoundsAndOffThePanels()
        {
            for (var degrees = 0; degrees < 360; degrees += 7)
            {
                var radians = degrees * Mathf.Deg2Rad;
                var direction = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
                var at = EdgeMarkerMath.Clamp(Center, direction, Bounds);
                Assert.GreaterOrEqual(at.x, Bounds.xMin - 0.01f, "angle " + degrees);
                Assert.LessOrEqual(at.x, Bounds.xMax + 0.01f, "angle " + degrees);
                Assert.GreaterOrEqual(at.y, Bounds.yMin - 0.01f, "angle " + degrees);
                Assert.LessOrEqual(at.y, Bounds.yMax + 0.01f, "angle " + degrees);
                var onEdge = Mathf.Abs(at.x - Bounds.xMin) < 0.01f || Mathf.Abs(at.x - Bounds.xMax) < 0.01f || Mathf.Abs(at.y - Bounds.yMin) < 0.01f || Mathf.Abs(at.y - Bounds.yMax) < 0.01f;
                Assert.IsTrue(onEdge, "angle " + degrees + " left the marker inside the frame");
            }
        }

        [Test]
        public void EdgeMarker_Metres_RoundsAndNeverGoesNegative()
        {
            Assert.AreEqual(18, EdgeMarkerMath.Metres(17.6f));
            Assert.AreEqual(0, EdgeMarkerMath.Metres(-3f));
            NumberText.Warm();
            Assert.AreEqual("18 m", NumberText.Metres(18));
            Assert.AreEqual("Quedas 1 de 3", NumberText.Falls(1, 3));
        }

        [Test]
        public void LessonStack_LearnedRowsBelow_LetTheRowsAboveDrop()
        {
            var learned = new bool[LessonStack.Count];
            var top = LessonStack.RowY(learned, LessonStack.Goal);
            var bottom = LessonStack.RowY(learned, LessonStack.Dash);
            Assert.Greater(top, bottom);
            learned[LessonStack.Move] = true;
            learned[LessonStack.Strike] = true;
            Assert.Less(LessonStack.RowY(learned, LessonStack.Goal), top);
            Assert.AreEqual(LessonStack.RowY(learned, LessonStack.Dash), bottom, 0.001f, "the last row moved");
            Assert.AreEqual(LessonStack.Count, GameText.LessonKeys.Length);
            Assert.AreEqual(LessonStack.Count, GameText.LessonPad.Length);
        }

        [Test]
        public void HudArrow_Cover_PointsRight()
        {
            Assert.Greater(HudArrow.Cover(new Vector2(24f, 16f)), 0.9f, "the tip is empty");
            Assert.Greater(HudArrow.Cover(new Vector2(8f, 16f)), 0.9f, "the base is empty");
            Assert.Less(HudArrow.Cover(new Vector2(24f, 27f)), 0.1f, "the arrow fills its corner");
            Assert.Less(HudArrow.Cover(new Vector2(2f, 16f)), 0.1f, "the arrow spills past its base");
        }

        [Test]
        public void HudType_Fonts_LoadOneFamilyOnAFourStepScale()
        {
            var regular = HudType.Load(HudType.RegularPath);
            var bold = HudType.Load(HudType.BoldPath);
            StringAssert.Contains("Inter", regular.name);
            StringAssert.Contains("Inter", bold.name);
            Assert.AreNotSame(regular, bold);
            Assert.Less(HudType.Small, HudType.Body);
            Assert.Less(HudType.Body, HudType.Head);
            Assert.Less(HudType.Head, HudType.Display);
        }

        [Test]
        public void GameText_EveryLine_KeepsTheTextRules()
        {
            var english = new Regex(@"\b(Select|Start|Wave|Combo|Kills|Level|Press|Ready|Back)\b");
            foreach (var line in Lines())
            {
                Assert.IsFalse(line.Contains("!"), "exclamation in: " + line);
                Assert.IsFalse(line.Contains("\u2014") || line.Contains("\u2013") || line.Contains("--"), "dash in: " + line);
                Assert.IsFalse(english.IsMatch(line), "English word in: " + line);
                Assert.IsFalse(Regex.IsMatch(line, @"\bnão é\b.*\bé\b"), "not X but Y in: " + line);
            }
            Assert.AreEqual(Enum.GetValues(typeof(CommanderGain)).Length, GameText.GainFormats.Length);
        }

        private static IEnumerable<string> Lines()
        {
            foreach (var field in typeof(GameText).GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                if (field.FieldType == typeof(string))
                {
                    yield return (string)field.GetValue(null);
                }
                else if (field.FieldType == typeof(string[]))
                {
                    foreach (var line in (string[])field.GetValue(null))
                    {
                        yield return line;
                    }
                }
            }
        }
    }
}
