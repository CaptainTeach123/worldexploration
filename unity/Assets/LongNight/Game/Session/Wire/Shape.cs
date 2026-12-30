#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using LongNight.Rules;

namespace LongNight.Session
{
    /// <summary>
    /// How one type travels. Shapes are worked out from the fields of the messages themselves, so that a new field or a
    /// new event in the rules travels without a change here. Both ends compare <see cref="MessageCodec.Schema"/> before
    /// they speak, which makes this safe.
    /// </summary>
    internal abstract class Shape
    {
        private static readonly Dictionary<Type, Shape> Known = new Dictionary<Type, Shape>();

        public abstract void Write(object? v, WireWriter to);
        public abstract object? Read(ref WireReader from);
        /// <summary>Adds everything that both ends must agree on.</summary>
        public abstract void Describe(HashSet<Type> seen, List<string> into);

        public static Shape Of(Type type)
        {
            lock (Known)
            {
                if (Known.TryGetValue(type, out Shape? known)) return known;
                // A type may contain itself, so it is known before its parts are.
                var later = new Deferred();
                Known[type] = later;
                Shape made = Make(type);
                later.Target = made;
                return Known[type] = made;
            }
        }

        private static Shape Make(Type t)
        {
            if (t == typeof(bool)) return new Simple("bool", (v, w) => w.Byte((bool)v ? (byte)1 : (byte)0), (ref WireReader r) => r.Byte() != 0);
            if (t == typeof(int)) return new Simple("int", (v, w) => w.Whole((int)v), (ref WireReader r) => Narrow(r.Whole()));
            if (t == typeof(long)) return new Simple("long", (v, w) => w.Whole((long)v), (ref WireReader r) => r.Whole());
            if (t == typeof(double)) return new Simple("double", (v, w) => w.Number((double)v), (ref WireReader r) => r.Number());
            if (t == typeof(float)) return new Simple("float", (v, w) => w.Number((float)v), (ref WireReader r) => (float)r.Number());
            if (t == typeof(string)) return new TextShape();
            if (t.IsEnum) return new EnumShape(t);
            // Moves come from a table that both ends have, so their name is enough.
            if (t == typeof(Move)) return new Simple("move", (v, w) => w.Text(((Move)v).Id), (ref WireReader r) => Moves.TryGet(r.Text(), out Move m) ? m : throw new InvalidDataException("Unknown move."));
            Type? inner = Nullable.GetUnderlyingType(t);
            if (inner != null) return new OptionalShape(Of(inner));
            if (t.IsArray) return new ListShape(t.GetElementType()!, false);
            if (t.IsGenericType)
            {
                Type g = t.GetGenericTypeDefinition();
                Type[] a = t.GetGenericArguments();
                if (g == typeof(List<>)) return new ListShape(a[0], true);
                if (g == typeof(IReadOnlyList<>) || g == typeof(IReadOnlyCollection<>) || g == typeof(IEnumerable<>)) return new ListShape(a[0], false);
                if (g == typeof(Dictionary<,>) || g == typeof(IReadOnlyDictionary<,>)) return new MapShape(a[0], a[1]);
            }
            if (t.IsAbstract && t.IsClass) return new FamilyShape(t);
            if (t.IsClass || t.IsValueType) return new FieldsShape(t);
            throw new NotSupportedException($"{t} cannot be sent. Teach {nameof(Shape)} how.");
        }

        private static object Narrow(long v)
        {
            if (v < int.MinValue || v > int.MaxValue) throw new InvalidDataException("A number is out of range.");
            return (int)v;
        }

        private delegate object Reader(ref WireReader from);

        private sealed class Deferred : Shape
        {
            public Shape Target = null!;
            public override void Write(object? v, WireWriter to) => Target.Write(v, to);
            public override object? Read(ref WireReader from) => Target.Read(ref from);
            public override void Describe(HashSet<Type> seen, List<string> into) => Target.Describe(seen, into);
        }

        private sealed class Simple : Shape
        {
            private readonly string _name;
            private readonly Action<object, WireWriter> _write;
            private readonly Reader _read;
            public Simple(string name, Action<object, WireWriter> write, Reader read) { _name = name; _write = write; _read = read; }
            public override void Write(object? v, WireWriter to) => _write(v!, to);
            public override object? Read(ref WireReader from) => _read(ref from);
            public override void Describe(HashSet<Type> seen, List<string> into) => into.Add(_name);
        }

        private sealed class TextShape : Shape
        {
            public override void Write(object? v, WireWriter to) => to.Text((string?)v);
            public override object? Read(ref WireReader from) => from.Text();
            public override void Describe(HashSet<Type> seen, List<string> into) => into.Add("text");
        }

        private sealed class EnumShape : Shape
        {
            private readonly Type _type;
            private readonly Dictionary<long, object> _values = new Dictionary<long, object>();
            private readonly bool _flags;

            public EnumShape(Type type)
            {
                _type = type;
                _flags = type.IsDefined(typeof(FlagsAttribute), false);
                foreach (object v in Enum.GetValues(type)) _values[Convert.ToInt64(v)] = v;
            }

            public override void Write(object? v, WireWriter to) => to.Whole(Convert.ToInt64(v));

            public override object? Read(ref WireReader from)
            {
                long n = from.Whole();
                if (_values.TryGetValue(n, out object? v)) return v;
                if (_flags && n >= 0 && n <= int.MaxValue) return Enum.ToObject(_type, n);
                throw new InvalidDataException($"{n} is not a {_type.Name}.");
            }

            public override void Describe(HashSet<Type> seen, List<string> into) => into.Add(_type.Name + ":" + string.Join(",", Enum.GetNames(_type)));
        }

        private sealed class OptionalShape : Shape
        {
            private readonly Shape _inner;
            public OptionalShape(Shape inner) => _inner = inner;
            public override void Write(object? v, WireWriter to) { to.Byte(v == null ? (byte)0 : (byte)1); if (v != null) _inner.Write(v, to); }
            public override object? Read(ref WireReader from) => from.Byte() == 0 ? null : _inner.Read(ref from);
            public override void Describe(HashSet<Type> seen, List<string> into) { into.Add("?"); _inner.Describe(seen, into); }
        }

        private sealed class ListShape : Shape
        {
            private readonly Type _element;
            private readonly Shape _shape;
            private readonly bool _asList;
            public ListShape(Type element, bool asList) { _element = element; _shape = Of(element); _asList = asList; }

            public override void Write(object? v, WireWriter to)
            {
                if (v == null) { to.Whole(-1); return; }
                if (v is IList list)
                {
                    to.Whole(list.Count);
                    for (int i = 0; i < list.Count; i++) _shape.Write(list[i], to);
                    return;
                }
                List<object?> all = ((IEnumerable)v).Cast<object?>().ToList();
                to.Whole(all.Count);
                foreach (object? e in all) _shape.Write(e, to);
            }

            public override object? Read(ref WireReader from)
            {
                long n = from.Whole();
                if (n == -1) return null;
                if (n < 0 || n > from.Left) throw new InvalidDataException("A list is longer than its message.");
                Array items = Array.CreateInstance(_element, (int)n);
                for (int i = 0; i < n; i++) items.SetValue(_shape.Read(ref from), i);
                return _asList ? Activator.CreateInstance(typeof(List<>).MakeGenericType(_element), items) : items;
            }

            public override void Describe(HashSet<Type> seen, List<string> into) { into.Add("["); _shape.Describe(seen, into); into.Add("]"); }
        }

        private sealed class MapShape : Shape
        {
            private readonly Shape _key, _value;
            private readonly Type _type;
            public MapShape(Type key, Type value) { _key = Of(key); _value = Of(value); _type = typeof(Dictionary<,>).MakeGenericType(key, value); }

            public override void Write(object? v, WireWriter to)
            {
                if (v == null) { to.Whole(-1); return; }
                var map = (IDictionary)v;
                to.Whole(map.Count);
                foreach (DictionaryEntry e in map) { _key.Write(e.Key, to); _value.Write(e.Value, to); }
            }

            public override object? Read(ref WireReader from)
            {
                long n = from.Whole();
                if (n == -1) return null;
                if (n < 0 || n > from.Left) throw new InvalidDataException("A table is longer than its message.");
                var map = (IDictionary)Activator.CreateInstance(_type)!;
                for (int i = 0; i < n; i++)
                {
                    object key = _key.Read(ref from) ?? throw new InvalidDataException("A table has a missing key.");
                    map[key] = _value.Read(ref from);
                }
                return map;
            }

            public override void Describe(HashSet<Type> seen, List<string> into) { into.Add("{"); _key.Describe(seen, into); _value.Describe(seen, into); into.Add("}"); }
        }

        /// <summary>One of several classes with a common base. Its number travels first.</summary>
        private sealed class FamilyShape : Shape
        {
            private readonly Type _root;
            private readonly Type[] _members;

            public FamilyShape(Type root)
            {
                _root = root;
                _members = root.Assembly.GetTypes().Where(t => !t.IsAbstract && root.IsAssignableFrom(t)).OrderBy(t => t.FullName, StringComparer.Ordinal).ToArray();
            }

            public override void Write(object? v, WireWriter to)
            {
                if (v == null) { to.Whole(-1); return; }
                int n = Array.IndexOf(_members, v.GetType());
                to.Whole(n);
                Of(_members[n]).Write(v, to);
            }

            public override object? Read(ref WireReader from)
            {
                long n = from.Whole();
                if (n == -1) return null;
                if (n < 0 || n >= _members.Length) throw new InvalidDataException($"Unknown kind of {_root.Name}.");
                return Of(_members[n]).Read(ref from);
            }

            public override void Describe(HashSet<Type> seen, List<string> into)
            {
                into.Add(_root.Name);
                if (!seen.Add(_root)) return;
                foreach (Type t in _members) { into.Add(t.Name); Of(t).Describe(seen, into); }
            }
        }

        private sealed class FieldsShape : Shape
        {
            private readonly Type _type;
            private readonly FieldInfo[] _fields;
            private Shape[]? _shapes;

            public FieldsShape(Type type)
            {
                _type = type;
                var fields = new List<FieldInfo>();
                for (Type? t = type; t != null && t != typeof(object); t = t.BaseType)
                    fields.AddRange(t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly).OrderBy(f => f.Name, StringComparer.Ordinal));
                _fields = fields.ToArray();
            }

            private Shape[] Shapes => _shapes ??= _fields.Select(f => Of(f.FieldType)).ToArray();

            public override void Write(object? v, WireWriter to)
            {
                if (!_type.IsValueType) { to.Byte(v == null ? (byte)0 : (byte)1); if (v == null) return; }
                Shape[] shapes = Shapes;
                for (int i = 0; i < _fields.Length; i++) shapes[i].Write(_fields[i].GetValue(v), to);
            }

            public override object? Read(ref WireReader from)
            {
                if (!_type.IsValueType && from.Byte() == 0) return null;
                object made = RuntimeHelpers.GetUninitializedObject(_type);
                Shape[] shapes = Shapes;
                for (int i = 0; i < _fields.Length; i++) _fields[i].SetValue(made, shapes[i].Read(ref from));
                return made;
            }

            public override void Describe(HashSet<Type> seen, List<string> into)
            {
                into.Add(_type.Name);
                if (!seen.Add(_type)) return;
                Shape[] shapes = Shapes;
                for (int i = 0; i < _fields.Length; i++) { into.Add(_fields[i].Name); shapes[i].Describe(seen, into); }
            }
        }
    }
}
