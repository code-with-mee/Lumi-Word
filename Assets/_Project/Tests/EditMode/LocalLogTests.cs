using System.IO;
using Lumi.Core;
using NUnit.Framework;

namespace Lumi.Tests
{
    public class LocalLogTests
    {
        [Test] public void WritesWarningsToFile()
        {
            var dir = Path.Combine(Path.GetTempPath(), "lumi-log-" + System.Guid.NewGuid());
            LocalLog.Stop();
            LocalLog.Start(dir);
            LocalLog.Write("WARNING", "hello tester", null);
            LocalLog.Stop();
            StringAssert.Contains("hello tester", File.ReadAllText(Path.Combine(dir, "lumi_log.txt")));
            Directory.Delete(dir, true);
        }
    }
}
