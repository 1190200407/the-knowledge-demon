using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using STS2RitsuLib.Interop.AutoRegistration;

namespace ComicChess.KnowledgeDemon;

[RegisterPotion(typeof(KnowledgeDemonPotionPool))]
public sealed class ConcentratedCoffee : KnowledgeDemonPotionModel
{
    /// <summary>
    ///     藏书库达到这个数量时，下一次记录就会触发知识过载。
    /// </summary>
    private const int OverloadThreshold = 9;

    private const int MaxRecordAttempts = 30;

    public override PotionRarity Rarity => PotionRarity.Rare;

    public override PotionUsage Usage => PotionUsage.CombatOnly;

    public override TargetType TargetType => TargetType.Self;

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        KnowledgeDemonKeywordHoverTips.FromRecord(),
        KnowledgeDemonKeywordHoverTips.FromKnowledgeOverload(),
    ];

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        _ = target;

        if (!BookLibraryUtility.PlayerHasBookLibraryAccess(Owner))
        {
            return;
        }

        var selection = (await CardSelectCmd.FromHand(
            choiceContext,
            Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, 1, 1),
            null,
            this)).FirstOrDefault();

        if (selection is null)
        {
            return;
        }

        var libraryPile = BookLibraryUtility.TryGetLibraryPile(Owner);
        if (libraryPile is null)
        {
            return;
        }

        // 反复记录这张牌，直到藏书库到达过载阈值；最后一次记录会自动触发知识过载。
        var needed = Math.Max(0, OverloadThreshold - libraryPile.Cards.Count);
        for (var i = 0; i < needed && i < MaxRecordAttempts; i++)
        {
            if (CombatManager.Instance.IsOverOrEnding)
            {
                break;
            }

            await BookLibraryCmd.RecordToLibrary(choiceContext, Owner, selection, 1);
        }

        await BookLibraryCmd.TryTriggerKnowledgeOverloadIfThresholdReached(choiceContext, Owner, this);
    }
}
