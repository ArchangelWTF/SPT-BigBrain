using System;
using System.Collections.Generic;
using System.Linq;

namespace DrakiaXYZ.BigBrain
{
    internal class Utils
    {
        public static bool HasSameContents<T>(IEnumerable<T> collection1, IEnumerable<T> collection2)
        {
            if (collection1.Count() != collection2.Count())
            {
                return false;
            }

            if (collection1.Any(item => !collection2.Contains(item)))
            {
                return false;
            }

            return true;
        }

        internal static string CreateCollectionText<T>(IEnumerable<T> items, int maxItemsToList = 10)
        {
            int itemCount = items.Count();

            if (itemCount > maxItemsToList)
            {
                return $"{itemCount} {typeof(T).Name}s";
            }

            return string.Join(", ", items);
        }
    }
}
