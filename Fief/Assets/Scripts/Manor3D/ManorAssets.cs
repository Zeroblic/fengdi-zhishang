using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Fief
{
    // Each scene references its own exact art set, outside Resources.
    internal static class ManorAssets
    {
        static readonly Dictionary<string,Object> catalog = new();
        public static void Bind(Object[] items)
        {
            catalog.Clear();
            foreach(var item in items) catalog.Add(item.name, item);
        }
        public static T Get<T>(string key) where T:Object =>
            catalog.TryGetValue(key,out var item) && item is T typed ? typed :
                throw new InvalidOperationException("Missing manor art: "+key);
        public static void Clear() => catalog.Clear();
    }
}
