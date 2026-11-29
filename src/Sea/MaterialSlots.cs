using System;

namespace CRC3D3.FieldTweaks
{
    public static class MaterialSlots
    {
        public static bool Contains<T>(T[] slots, T item) where T : class
        {
            if (slots == null)
                return false;

            foreach (var slot in slots)
            {
                if (ReferenceEquals(slot, item))
                    return true;
            }

            return false;
        }

        public static T[] Append<T>(T[] slots, T item) where T : class
        {
            if (Contains(slots, item))
                return slots;

            if (slots == null)
                return new[] { item };

            var result = new T[slots.Length + 1];
            Array.Copy(slots, result, slots.Length);
            result[slots.Length] = item;
            return result;
        }

        public static T[] Remove<T>(T[] slots, T item) where T : class
        {
            if (slots == null)
                return Array.Empty<T>();

            var removedCount = 0;
            foreach (var slot in slots)
            {
                if (ReferenceEquals(slot, item))
                    removedCount++;
            }

            if (removedCount == 0)
                return slots;

            var result = new T[slots.Length - removedCount];
            var index = 0;
            foreach (var slot in slots)
            {
                if (!ReferenceEquals(slot, item))
                    result[index++] = slot;
            }

            return result;
        }
    }
}
