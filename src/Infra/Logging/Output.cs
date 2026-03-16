namespace Orgentics.Infra.Logging
{
    public static class Output
    {
        static readonly SemaphoreSlim SemaphoreSlim = new(1, 1);

        public static void WriteLine(string line, ConsoleColor foregroundColor = ConsoleColor.White, ConsoleColor backgroundColor = ConsoleColor.Black)
        {
            SemaphoreSlim.Wait();
            var oldBackgroundColor = Console.BackgroundColor;
            var oldForegroundColor = Console.ForegroundColor;
            Console.BackgroundColor = backgroundColor;
            Console.ForegroundColor = foregroundColor;
            Console.WriteLine(line);
            Console.BackgroundColor = oldBackgroundColor;
            Console.ForegroundColor = oldForegroundColor;
            SemaphoreSlim.Release();
        }
    }
}
