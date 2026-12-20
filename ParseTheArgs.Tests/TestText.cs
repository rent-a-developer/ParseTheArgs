using System;

namespace ParseTheArgs.Tests
{
    internal static class TestText
    {
        internal static String WithPlatformLineEndings(String text)
        {
            return text.Replace("\r\n", "\n").Replace("\n", Environment.NewLine);
        }
    }
}
