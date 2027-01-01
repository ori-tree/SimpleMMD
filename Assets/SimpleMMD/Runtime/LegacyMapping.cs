using System;

namespace OriTree.SimpleMMD
{
    [Serializable]
    public sealed class ShapeMapping
    {
        public string target, first, second;
        public float firstPercent, secondPercent;
        public bool blend, overwrite;

        internal ShapeMapping Copy() => (ShapeMapping)MemberwiseClone();

        internal bool Matches(ShapeMapping other) =>
            other != null && target == other.target && first == other.first && second == other.second &&
            firstPercent.Equals(other.firstPercent) && secondPercent.Equals(other.secondPercent) &&
            blend == other.blend && overwrite == other.overwrite;
    }

    public static class LegacyMapping
    {
        // WataOfuton MMDSetup 2025.02.11 and 2026.02.26 (CC0). Keep the source order and use AAO's highlight target.
        public static readonly string[] Targets =
            "まばたき 笑い ウィンク ウィンク右 ウィンク２ ｳｨﾝｸ２右 なごみ はぅ びっくり じと目 ｷﾘｯ なぬ！ 白目 星目 はぁと 瞳大 瞳小 恐ろしい子！ ハイライト消 あ い う え お ん ▲ ∧ ワ □ ω ω□ えー はんっ！ にやり にやり２ にっこり ぺろっ てへぺろ てへぺろ２ 真面目 困る にこり 怒り 上 下 照れ 涙".Split(' ');

        public static string Resolve(string stored, int popup, string[] names)
        {
            if (!string.IsNullOrEmpty(stored)) return stored;
            if (popup == 0) return "";
            if (popup < 0 || popup > names.Length)
                throw new ArgumentException("Missing source blend shape index: " + popup);
            string name = names[popup - 1];
            if (string.IsNullOrEmpty(name) || Array.IndexOf(names, name) != Array.LastIndexOf(names, name))
                throw new ArgumentException("Missing or duplicate blend shape at index " + popup);
            return name;
        }
    }
}
