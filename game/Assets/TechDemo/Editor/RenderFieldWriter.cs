using System.Globalization;
using UnityEditor;
using UnityEngine;

namespace TechDemo.Editor
{
    public sealed class RenderFieldWriter
    {
        private readonly Object _target;
        private readonly SerializedObject _serialized;
        private readonly string _owner;

        public RenderFieldWriter(Object target, string owner)
        {
            _target = target;
            _serialized = new SerializedObject(target);
            _owner = owner;
        }

        public int Verified { get; private set; }

        public int Changed { get; private set; }

        public int Missing { get; private set; }

        public void Bool(string path, bool value)
        {
            var property = Find(path, SerializedPropertyType.Boolean);
            if (property == null || property.boolValue == value)
            {
                return;
            }

            Record(path, property.boolValue ? "true" : "false", value ? "true" : "false");
            property.boolValue = value;
        }

        public void Int(string path, int value)
        {
            var property = Find(path, SerializedPropertyType.Integer, SerializedPropertyType.Enum);
            if (property == null || property.intValue == value)
            {
                return;
            }

            Record(path, property.intValue.ToString(CultureInfo.InvariantCulture), value.ToString(CultureInfo.InvariantCulture));
            property.intValue = value;
        }

        public void Float(string path, float value)
        {
            var property = Find(path, SerializedPropertyType.Float);
            if (property == null || Mathf.Approximately(property.floatValue, value))
            {
                return;
            }

            Record(path, property.floatValue.ToString(CultureInfo.InvariantCulture), value.ToString(CultureInfo.InvariantCulture));
            property.floatValue = value;
        }

        public void Pair(string path, Vector2 value)
        {
            var property = Find(path, SerializedPropertyType.Vector2);
            if (property == null || property.vector2Value == value)
            {
                return;
            }

            Record(path, property.vector2Value.ToString("F3"), value.ToString("F3"));
            property.vector2Value = value;
        }

        public void Triple(string path, Vector3 value)
        {
            var property = Find(path, SerializedPropertyType.Vector3);
            if (property == null || property.vector3Value == value)
            {
                return;
            }

            Record(path, property.vector3Value.ToString("F3"), value.ToString("F3"));
            property.vector3Value = value;
        }

        public bool Apply()
        {
            if (Changed > 0)
            {
                _serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(_target);
            }

            RenderSetupLog.Info(_owner + ": verified " + Verified + " fields, changed " + Changed + ", missing " + Missing);
            return Changed > 0;
        }

        private SerializedProperty Find(string path, SerializedPropertyType expected, SerializedPropertyType alternative = SerializedPropertyType.Generic)
        {
            var property = _serialized.FindProperty(path);
            if (property == null)
            {
                Missing++;
                RenderSetupLog.Warn(_owner + ": field " + path + " not found");
                return null;
            }

            if (property.propertyType != expected && (alternative == SerializedPropertyType.Generic || property.propertyType != alternative))
            {
                Missing++;
                RenderSetupLog.Warn(_owner + ": field " + path + " is " + property.propertyType + ", expected " + expected);
                return null;
            }

            Verified++;
            return property;
        }

        private void Record(string path, string from, string to)
        {
            Changed++;
            RenderSetupLog.Change(_owner + "." + path + " " + from + " -> " + to);
        }
    }
}
