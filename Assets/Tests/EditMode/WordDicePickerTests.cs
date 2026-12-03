using System.Collections.Generic;
using NUnit.Framework;

/// <summary>Kelime zarı testleri: havuz yalnızca kullanılmamış kelimeler, büyük tehditler ayara bağlı, aynı kelime üst üste gelmez.</summary>
public class WordDicePickerTests
{
    static WordEntry Word(string id, string scope = WordEntry.ScopeTarget) => new WordEntry { id = id, display = id, scope = scope };

    static List<WordEntry> Words() => new List<WordEntry>
    {
        Word("kurt"), Word("ari"), Word("kalkan", WordEntry.ScopeSelf), Word("nukleer", WordEntry.ScopeGlobal),
    };

    static List<string> Ids(List<WordEntry> words)
    {
        var ids = new List<string>();
        foreach (WordEntry w in words) ids.Add(w.id);
        return ids;
    }

    [Test]
    public void Pool_SkipsUsedAndGlobalWords_ByDefault()
    {
        List<WordEntry> pool = WordDicePicker.Pool(Words(), id => id == "kurt", false);
        CollectionAssert.AreEqual(new[] { "ari", "kalkan" }, Ids(pool));
    }

    [Test]
    public void Pool_IncludesGlobalWords_WhenEnabled()
    {
        List<WordEntry> pool = WordDicePicker.Pool(Words(), null, true);
        CollectionAssert.Contains(Ids(pool), "nukleer");
    }

    [Test]
    public void Pick_EmptyPool_ReturnsNull()
    {
        Assert.IsNull(WordDicePicker.Pick(Words(), id => true, true, new System.Random(1)));
        Assert.IsNull(WordDicePicker.Pick(null, null, true, new System.Random(1)));
    }

    [Test]
    public void Pick_AlwaysFromThePool_AndNeverRepeatsTheWordInTheBox()
    {
        List<WordEntry> words = Words();
        var random = new System.Random(7);
        WordEntry last = null;
        var seen = new HashSet<string>();
        for (int i = 0; i < 200; i++)
        {
            WordEntry picked = WordDicePicker.Pick(words, id => id == "kurt", false, random, last);
            Assert.IsNotNull(picked);
            Assert.AreNotEqual("kurt", picked.id);
            Assert.AreNotEqual("nukleer", picked.id);
            Assert.AreNotSame(last, picked);
            seen.Add(picked.id);
            last = picked;
        }
        Assert.AreEqual(2, seen.Count, "Havuzdaki her kelime gelebilmeli");
    }

    [Test]
    public void Pick_SingleWordLeft_CanRepeat()
    {
        List<WordEntry> words = Words();
        WordEntry only = words[1];
        Assert.AreSame(only, WordDicePicker.Pick(words, id => id != "ari", false, new System.Random(3), only));
    }
}
