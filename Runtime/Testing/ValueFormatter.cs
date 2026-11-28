using System.Collections;
using System.Runtime.CompilerServices;
using System.Text;

namespace Sinkii09.UIFramework.Testing
{
    /// <summary>Readable text for failing cases: lists as [a, b], tuples as (a, b), strings quoted.</summary>
    public static class ValueFormatter
    {
        private const int MaxItems = 50;

        public static string Describe(object value)
        {
            switch (value)
            {
                case null: return "null";
                case string text: return $"\"{text}\"";
                case ITuple tuple: return DescribeTuple(tuple);
                case IEnumerable items: return DescribeItems(items);
                default: return value.ToString();
            }
        }

        private static string DescribeTuple(ITuple tuple)
        {
            var text = new StringBuilder("(");
            for (var i = 0; i < tuple.Length; i++)
            {
                if (i > 0) text.Append(", ");
                text.Append(Describe(tuple[i]));
            }
            return text.Append(')').ToString();
        }

        private static string DescribeItems(IEnumerable items)
        {
            var text = new StringBuilder("[");
            var count = 0;
            foreach (var item in items)
            {
                if (count > 0) text.Append(", ");
                if (count == MaxItems) return text.Append("…]").ToString();
                text.Append(Describe(item));
                count++;
            }
            return text.Append(']').ToString();
        }
    }
}
