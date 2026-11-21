using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using STS2RitsuLib.Scaffolding.Content;

namespace ComicChess.KnowledgeDemon;

public abstract class KnowledgeDemonCardModel : ModCardTemplate
{
    private const string PlaceholderPortraitPath = "res://KnowledgeDemon/images/card_portraits/card.png";

    /// <summary>Small hand/card-library portrait.</summary>
    public override string PortraitPath => ResolvePortraitPath();

    /// <summary>
    ///     RitsuLib-facing portrait override. Since 0.113 the inspect card screen renders
    ///     <c>CardModel.BigPortrait</c>, which is resolved through RitsuLib's asset patches from this
    ///     property (it no longer falls back to <see cref="PortraitPath" /> for mod cards).
    /// </summary>
    public override string? CustomPortraitPath => ResolvePortraitPath();

    /// <summary>Packed-png path used by <c>HasPortrait</c> / <c>BigPortrait</c> fallbacks.</summary>
    protected override string PortraitPngPath => ResolvePortraitPath();

    /// <summary>Asset profile consumed by RitsuLib's card asset patches (inspect screen art).</summary>
    public override CardAssetProfile AssetProfile => new() { PortraitPath = ResolvePortraitPath() };

    protected KnowledgeDemonCardModel(
        int energyCost,
        CardType type,
        CardRarity rarity,
        TargetType targetType,
        bool shouldShowInCardLibrary)
        : base(energyCost, type, rarity, targetType, shouldShowInCardLibrary)
    {
    }

    private string ResolvePortraitPath()
    {
        var portraitPath = $"res://KnowledgeDemon/images/card_portraits/{ResolvePortraitKey()}.png";
        return ResourceLoader.Exists(portraitPath)
            ? portraitPath
            : PlaceholderPortraitPath;
    }

    private string ResolvePortraitKey() =>
        Id.Entry.ToUpperInvariant().Replace("KNOWLEDGE_DEMON_CARD_", "");
}
