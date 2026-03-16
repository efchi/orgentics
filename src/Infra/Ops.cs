namespace Orgentics.Infra
{
    internal static class Ops
    {
        public static void Times(int count, Action lambda)
        {
            if (count <= 0)
                return;

            for (int i = 0; i < count; i++)
                lambda();
        }

        public static void Each<T>(IEnumerable<T> collection, Action<T> lambda)
        {
            foreach (var item in collection)
                lambda(item);
        }
    }
}
