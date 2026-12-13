using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CustomizeLib.BepInEx
{
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static class DataStoreBase
    {
        [EditorBrowsable(EditorBrowsableState.Never)]
        private static Dictionary<string, object> Datas { get; set; } = [];

        [EditorBrowsable(EditorBrowsableState.Never)]
        public static T Get<T>(string key, IDataKeyFormatter? formatter = null)
        {
            if (formatter != null) key = formatter.FormatKey(key);
            if (Datas.TryGetValue(key, out var data)) return (T)data;
            throw new ArgumentException($"Not found data with key {key}");
        }

        [EditorBrowsable(EditorBrowsableState.Never)]
        public static bool TryGet<T>(string key, out T data, IDataKeyFormatter? formatter = null)
        {
            if (formatter != null) key = formatter.FormatKey(key);
            if (Datas.TryGetValue(key, out var tmp))
            {
                data = (T)tmp;
                return true;
            }
            data = default!;
            return false;
        }

        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void Set<T>(string key, T value, IDataKeyFormatter? formatter = null)
        {
            if (formatter != null) key = formatter.FormatKey(key);
            Datas[key] = value!;
        }
    }

    public static class DataStore
    {
        public static StoreDataBox<T> Get<T>(string key, IDataKeyFormatter? formatter = null) => new(key, formatter);
    }

    public struct StoreDataBox<TData>(string key, IDataKeyFormatter? formatter = null)
    {
        public readonly TData Value
        {
            get => Unbox();
            set => Store(value);
        }

        private string Key { get; set; } = key;
        private IDataKeyFormatter? Formatter { get; set; } = formatter;

        public readonly TData Unbox() => DataStoreBase.Get<TData>(Key, Formatter);
        public readonly StoreDataBox<TData> Store(TData data)
        {
            DataStoreBase.Set(Key, data, Formatter);
            return this;
        }
        public readonly StoreDataBox<TData> WithDefaultValue(TData data) => Store(data);

        public static implicit operator TData(StoreDataBox<TData> box) => box.Unbox();
    }
}
