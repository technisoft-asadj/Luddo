using NUnit.Framework;
using UnityEngine;
using Ludo.Core;

namespace Ludo.Tests
{
    public class TranslatorTests
    {
        static Translator Load() => new Translator(Resources.Load<TextAsset>("translations").text);

        [Test]
        public void EveryLineHasAllFourLanguagesAndKeepsItsNumbers()
        {
            foreach (var raw in Resources.Load<TextAsset>("translations").text.Split('\n'))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                var parts = line.Split('~');
                Assert.AreEqual(5, parts.Length, line);
                for (int i = 1; i < 5; i++)
                {
                    Assert.IsNotEmpty(parts[i], line);
                    foreach (var mark in new[] { "{0}", "{1}", "*" })
                        Assert.AreEqual(parts[0].Contains(mark), parts[i].Contains(mark), line + " / language " + i);
                }
            }
        }

        [Test]
        public void NumbersNamesAndSeveralLinesAreHandled()
        {
            var table = Load();
            Assert.IsNull(table.Translate("Play Online", 0));
            Assert.IsNotNull(table.Translate("Play Online", 1));
            StringAssert.Contains("3", table.Translate("1 of 3 done today", 2));
            StringAssert.Contains("Ali", table.Translate("Ali's turn", 3));
            StringAssert.Contains("CPU 2", table.Translate("Hunter: CPU 2\nsomething else", 4));
            Assert.IsNull(table.Translate("zzz", 1));
        }

        [Test]
        public void OnlyTheJoinedScriptsNeedThePhone()
        {
            Assert.IsTrue(Translator.NeedsPhoneText("اردو"));
            Assert.IsTrue(Translator.NeedsPhoneText("বাংলা"));
            Assert.IsFalse(Translator.NeedsPhoneText("Hello 123"));
        }
    }
}
