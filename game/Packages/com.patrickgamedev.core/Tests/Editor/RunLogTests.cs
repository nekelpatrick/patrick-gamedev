using System.IO;
using NUnit.Framework;

namespace PatrickGamedev.Core.Tests
{
    public class RunLogTests
    {
        [Test]
        public void ToJsonLines_ThreeMarks_WritesThreeLinesWithFields()
        {
            var log = new RunLog();
            log.Begin("seed-42");
            log.Mark("kill", 1.5f, 1f);
            log.Mark("kill", 2f, 1f);
            log.Mark("hour", 60f, 2f);
            var lines = log.ToJsonLines().TrimEnd('\n').Split('\n');
            Assert.AreEqual(3, lines.Length);
            Assert.AreEqual("{\"run\":\"seed-42\",\"t\":1.5,\"e\":\"kill\",\"v\":1}", lines[0]);
            Assert.AreEqual(2, log.CountOf("kill"));
        }

        [Test]
        public void AppendTo_MissingFolder_CreatesFileAndAppends()
        {
            var folder = Path.Combine(Path.GetTempPath(), "runlog-test-" + System.Guid.NewGuid().ToString("N"));
            var path = Path.Combine(folder, "runs.jsonl");
            try
            {
                var log = new RunLog();
                log.Begin("a");
                log.Mark("start", 0f);
                log.AppendTo(path);
                log.AppendTo(path);
                Assert.AreEqual(2, File.ReadAllLines(path).Length);
            }
            finally
            {
                if (Directory.Exists(folder))
                {
                    Directory.Delete(folder, true);
                }
            }
        }
    }
}
