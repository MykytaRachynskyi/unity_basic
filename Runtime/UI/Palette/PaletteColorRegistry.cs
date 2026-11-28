using System;
using System.Collections.Generic;
#if UNITY_6000_4_OR_NEWER
using ObjectId = UnityEngine.EntityId;
#else
using ObjectId = System.Int32;
#endif

namespace Basic.UI
{
    internal static class PaletteColorRegistry
    {
        private readonly struct RegistryKey : IEquatable<RegistryKey>
        {
            public readonly ObjectId PaletteInstanceId;
            public readonly GUID ColorGuid;

            public RegistryKey(ObjectId paletteInstanceId, GUID colorGuid)
            {
                PaletteInstanceId = paletteInstanceId;
                ColorGuid = colorGuid;
            }

            public bool Equals(RegistryKey other) =>
                PaletteInstanceId == other.PaletteInstanceId && ColorGuid == other.ColorGuid;

            public override bool Equals(object obj) => obj is RegistryKey other && Equals(other);

            public override int GetHashCode() => HashCode.Combine(PaletteInstanceId, ColorGuid);
        }

#if UNITY_6000_4_OR_NEWER
        private static ObjectId GetId(ColorPalette palette) => palette.GetEntityId();
#else
        private static ObjectId GetId(ColorPalette palette) => palette.GetInstanceID();
#endif

        private static readonly Dictionary<RegistryKey, List<BasicImage>> Consumers = new();
        private static readonly Dictionary<BasicImage, RegistryKey> ConsumerKeys = new();

        public static void Register(BasicImage consumer, ColorPalette palette, GUID guid)
        {
            Unregister(consumer);

            if (consumer == null || palette == null || guid == default)
                return;

            var key = new RegistryKey(GetId(palette), guid);
            if (!Consumers.TryGetValue(key, out var list))
            {
                list = new List<BasicImage>();
                Consumers[key] = list;
            }

            list.Add(consumer);
            ConsumerKeys[consumer] = key;
        }

        public static void Unregister(BasicImage consumer)
        {
            if (consumer == null || !ConsumerKeys.TryGetValue(consumer, out var key))
                return;

            ConsumerKeys.Remove(consumer);

            if (!Consumers.TryGetValue(key, out var list))
                return;

            list.Remove(consumer);
            if (list.Count == 0)
                Consumers.Remove(key);
        }

        public static void Notify(ColorPalette palette, GUID guid)
        {
            if (palette == null || guid == default)
                return;

            var key = new RegistryKey(GetId(palette), guid);
            if (!Consumers.TryGetValue(key, out var list))
                return;

            for (var i = list.Count - 1; i >= 0; i--)
            {
                var consumer = list[i];
                if (consumer != null)
                    consumer.ApplyResolvedColor();
            }
        }
    }
}
