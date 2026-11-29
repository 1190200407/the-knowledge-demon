using System;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.CardTags;
using STS2RitsuLib.Content;
using STS2RitsuLib.Keywords;

namespace ComicChess.KnowledgeDemon;

/// <summary>
/// 知识恶魔「藏书库」卡牌标签：只要牌涉及藏书库 / 记录 / 具象 / 抉择 / 独一，
/// 就统一打上这一个标签，供其它系统按标签判断。
/// </summary>
public static class KnowledgeDemonCardTag
{
    private static readonly Lazy<CardTag> LibraryTag = new(() => Resolve("library"));

    public static CardTag Library => LibraryTag.Value;

    private static CardTag Resolve(string stem) =>
        ModCardTagRegistry.GetCardTag(ModContentRegistry.GetQualifiedCardTagId(Entry.ModId, stem));

    /// <summary>给一张牌补齐藏书库标签（幂等，可重复调用）。</summary>
    public static void ApplyTo(CardModel card)
    {
        try
        {
            if (card.Tags.Contains(Library))
            {
                return;
            }

            string text;
            try
            {
                text = card.Description.GetRawText();
            }
            catch
            {
                text = string.Empty;
            }

            if (HasAnyLibraryKeyword(card) || ContainsLibraryTerm(text))
            {
                card.AddModCardTag(Library);
            }
        }
        catch (Exception ex)
        {
            Entry.Logger.Warn($"[CardTag] 打标签失败: {card.Id.Entry}: {ex.Message}");
        }
    }

    /// <summary>该牌是否带有藏书库标签。</summary>
    public static bool HasLibraryTag(CardModel card) => card.Tags.Contains(Library);

    private static bool HasAnyLibraryKeyword(CardModel card) =>
        card.HasModKeyword(ModKeywordRegistry.GetCardKeyword(KnowledgeDemonKeyword.Library))
        || card.HasModKeyword(ModKeywordRegistry.GetCardKeyword(KnowledgeDemonKeyword.Record))
        || card.HasModKeyword(ModKeywordRegistry.GetCardKeyword(KnowledgeDemonKeyword.Materialize))
        || card.HasModKeyword(ModKeywordRegistry.GetCardKeyword(KnowledgeDemonKeyword.Choose))
        || card.HasModKeyword(ModKeywordRegistry.GetCardKeyword(KnowledgeDemonKeyword.Unique));

    private static bool ContainsLibraryTerm(string text) =>
        Contains(text, "藏书库")
        || Contains(text, "Library")
        || Contains(text, "蔵書庫")
        || Contains(text, "记录")
        || Contains(text, "Record")
        || Contains(text, "記録")
        || Contains(text, "具象")
        || Contains(text, "Materialize")
        || Contains(text, "抉择")
        || Contains(text, "Choose")
        || Contains(text, "選択")
        || Contains(text, "独一")
        || Contains(text, "Unique")
        || Contains(text, "唯一");

    private static bool Contains(string text, string term) =>
        text.Contains(term, StringComparison.OrdinalIgnoreCase);
}
