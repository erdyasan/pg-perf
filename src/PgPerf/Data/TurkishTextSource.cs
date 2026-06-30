namespace PgPerf.Data;

public static class TurkishTextSource
{
    private static readonly string[] Roots =
    [
        "istanbul", "ankara", "izmir", "sokak", "cadde", "mahalle", "ev", "apartman",
        "okul", "hastane", "restoran", "kafe", "market", "park", "bahçe", "köprü",
        "meydan", "otobüs", "durak", "araba", "bisiklet", "defter", "kalem", "kitap",
        "bilgisayar", "telefon", "masa", "sandalye", "kapı", "pencere", "duvar", "çatı",
        "merdiven", "asansör", "lamba", "televizyon", "radyo", "saat", "gözlük",
        "anahtar", "cüzdan", "çanta", "ayakkabı", "elbise", "gömlek", "pantolon",
        "ceket", "şapka", "eldiven", "yağmur", "güneş", "rüzgar", "bulut", "deniz",
        "dağ", "orman", "nehir", "göl", "ada", "vadi", "tepe", "kıyı", "liman",
        "fabrika", "ofis", "bina", "depo", "garaj", "istasyon", "havalimanı",
        "terminal", "peron", "bilet", "yolcu", "şoför", "öğretmen", "doktor",
        "mühendis", "avukat", "mimar", "yazar", "şair", "ressam", "müzisyen",
        "oyuncu", "sporcu", "öğrenci", "memur", "işçi", "çiftçi", "balıkçı",
        "fırıncı", "kasap", "manav", "terzi", "berber"
    ];

    private static readonly string[] Suffixes = ["ler", "lar", "de", "da", "den", "dan", "e", "a", "i", "ı"];

    public static string GenerateSentence(Random rng, string? targetWord = null)
    {
        var wordCount = rng.Next(5, 21);
        var words = new List<string>(wordCount);
        int targetIdx = targetWord != null ? rng.Next(1, wordCount - 1) : -1;

        for (int i = 0; i < wordCount; i++)
        {
            string word;
            if (i == targetIdx && targetWord != null)
            {
                word = targetWord;
            }
            else
            {
                word = Roots[rng.Next(Roots.Length)];
                // Apply random suffix
                if (rng.NextDouble() < 0.6)
                {
                    word += Suffixes[rng.Next(Suffixes.Length)];
                }
            }
            words.Add(word);
        }

        return string.Join(" ", words);
    }

    public static string GenerateParagraph(Random rng, int minSentences = 2, int maxSentences = 6, string? targetWord = null)
    {
        var sentenceCount = rng.Next(minSentences, maxSentences + 1);
        var sentences = new string[sentenceCount];

        for (int i = 0; i < sentenceCount; i++)
        {
            // Place target word in ~80% of sentences when specified
            var word = (targetWord != null && rng.NextDouble() < 0.8) ? targetWord : null;
            sentences[i] = GenerateSentence(rng, word);
        }

        return string.Join(". ", sentences);
    }
}
