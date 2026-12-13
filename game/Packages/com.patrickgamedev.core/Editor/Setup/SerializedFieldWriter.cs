using System;
using System.Globalization;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PatrickGamedev.Core.Editor
{
    public sealed class SerializedFieldWriter : IDisposable
    {
        private readonly Object _target;
        private readonly SerializedObject _serialized;
        private readonly string _owner;
        private int _pending;
        private bool _disposed;

        public SerializedFieldWriter(Object target, string owner)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }
            _target = target;
            _serialized = new SerializedObject(target);
            _owner = owner;
        }

        public int Verified { get; private set; }

        public int Changed { get; private set; }

        public int Missing { get; private set; }

        public bool IsDisposed => _disposed;

        public void Bool(string path, bool value)
        {
            var property = Find(path, SerializedPropertyType.Boolean);
            if (property == null || property.boolValue == value)
            {
                return;
            }
            Record(path, BoolText(property.boolValue), BoolText(value));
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

        public void Long(string path, long value)
        {
            var property = Find(path, SerializedPropertyType.Integer);
            if (property == null || property.longValue == value)
            {
                return;
            }
            Record(path, property.longValue.ToString(CultureInfo.InvariantCulture), value.ToString(CultureInfo.InvariantCulture));
            property.longValue = value;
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

        public void Vector2(string path, Vector2 value)
        {
            var property = Find(path, SerializedPropertyType.Vector2);
            if (property == null || property.vector2Value == value)
            {
                return;
            }
            Record(path, property.vector2Value.ToString("F3"), value.ToString("F3"));
            property.vector2Value = value;
        }

        public void Vector3(string path, Vector3 value)
        {
            var property = Find(path, SerializedPropertyType.Vector3);
            if (property == null || property.vector3Value == value)
            {
                return;
            }
            Record(path, property.vector3Value.ToString("F3"), value.ToString("F3"));
            property.vector3Value = value;
        }

        public void Color(string path, Color value)
        {
            var property = Find(path, SerializedPropertyType.Color);
            if (property == null || property.colorValue == value)
            {
                return;
            }
            Record(path, property.colorValue.ToString("F3"), value.ToString("F3"));
            property.colorValue = value;
        }

        public void String(string path, string value)
        {
            var wanted = value ?? string.Empty;
            var property = Find(path, SerializedPropertyType.String);
            if (property == null || property.stringValue == wanted)
            {
                return;
            }
            Record(path, Quote(property.stringValue), Quote(wanted));
            property.stringValue = wanted;
        }

        public void ObjectReference(string path, Object value)
        {
            var property = Find(path, SerializedPropertyType.ObjectReference);
            if (property == null || property.objectReferenceValue == value)
            {
                return;
            }
            if (value != null && EditorUtility.IsPersistent(_target) && !EditorUtility.IsPersistent(value))
            {
                throw new ArgumentException(_owner + "." + path + ": " + value.name + " is not an asset, so the asset cannot keep a reference to it", nameof(value));
            }
            Record(path, ReferenceText(property.objectReferenceValue), ReferenceText(value));
            property.objectReferenceValue = value;
        }

        public bool Apply()
        {
            ThrowIfDisposed();
            var applied = _pending > 0;
            if (applied)
            {
                _serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(_target);
                _pending = 0;
            }
            SetupLog.Info(_owner + ": verified " + Verified + " fields, changed " + Changed + ", missing " + Missing);
            return applied;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }
            _disposed = true;
            if (_pending > 0)
            {
                SetupLog.Warn(_owner + ": disposed with " + _pending + " changes not applied");
                _pending = 0;
            }
            _serialized.Dispose();
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(SerializedFieldWriter), _owner + ": the writer was disposed");
            }
        }

        private SerializedProperty Find(string path, SerializedPropertyType expected, SerializedPropertyType alternative = SerializedPropertyType.Generic)
        {
            ThrowIfDisposed();
            if (_pending == 0)
            {
                _serialized.Update();
            }
            var property = _serialized.FindProperty(path);
            if (property == null)
            {
                Missing++;
                SetupLog.Warn(_owner + ": field " + path + " not found");
                return null;
            }
            if (property.propertyType != expected && (alternative == SerializedPropertyType.Generic || property.propertyType != alternative))
            {
                Missing++;
                SetupLog.Warn(_owner + ": field " + path + " is " + property.propertyType + ", expected " + expected);
                return null;
            }
            Verified++;
            return property;
        }

        private void Record(string path, string from, string to)
        {
            Changed++;
            _pending++;
            SetupLog.Change(_owner + "." + path + " " + from + " -> " + to);
        }

        private static string BoolText(bool value)
        {
            return value ? "true" : "false";
        }

        private static string ReferenceText(Object value)
        {
            return value != null ? value.name : "none";
        }

        private static string Quote(string value)
        {
            return "\"" + value + "\"";
        }
    }
}
