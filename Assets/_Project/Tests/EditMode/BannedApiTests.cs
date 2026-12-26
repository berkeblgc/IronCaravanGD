// Proje kuralının bekçisi: oyun kodunda yasaklı hazır koleksiyon veya sıralama kullanılırsa test kırılır.
// Çalışma şekli basit: Scripts klasöründeki .cs dosyalarını okur, yasaklı ifadeleri arar.

using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class BannedApiTests
    {
        private static readonly string[] Banned =
        {
            "new Stack<", "new Queue<", "new LinkedList<", "new PriorityQueue<",
            ".Sort(", ".OrderBy(", "using System.Linq"
        };

        [Test]
        public void GameplayCode_DoesNotUseBannedApis()
        {
            string folder = Path.Combine(Application.dataPath, "_Project/Scripts");
            foreach (string file in Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories))
            {
                string code = File.ReadAllText(file);
                foreach (string word in Banned)
                {
                    Assert.IsFalse(code.Contains(word), Path.GetFileName(file) + " içinde yasaklı kullanım: " + word);
                }
            }
        }
    }
}
