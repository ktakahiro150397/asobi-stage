

using System;

namespace AsobiStage.cls
{
    public static class ConsoleExtension
    {
        public static void WriteLineError(string message)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine(message);
            Console.ResetColor();
        }
    }
}
