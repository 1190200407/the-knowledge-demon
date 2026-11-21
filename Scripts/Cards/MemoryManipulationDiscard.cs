using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using STS2RitsuLib.Interop.AutoRegistration;

namespace ComicChess.KnowledgeDemon;

/// <summary>
/// 「记忆操控」的选项之一：丢掉记忆（自己失去 1 能量，下一位玩家获得 2 能量，自己抽 1 张牌）。
/// 只用于选择屏展示，实际效果由 <see cref="MemoryManipulation"/> 结算。
/// </summary>
[RegisterCard(typeof(KnowledgeDemonCardPool))]
public sealed class MemoryManipulationDiscard : KnowledgeDemonCardModel
{
    private const int EnergyCostValue = 0;
    private const CardType TypeValue = CardType.Status;
    private const CardRarity RarityValue = CardRarity.Token;
    private const TargetType TargetTypeValue = TargetType.None;
    private const bool ShouldShowInCardLibraryValue = false;

    public MemoryManipulationDiscard()
        : base(EnergyCostValue, TypeValue, RarityValue, TargetTypeValue, ShouldShowInCardLibraryValue)
    {
    }

    /// <summary>描述里的两种能量数值，用能量图标格式显示。</summary>
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new EnergyVar("LoseEnergy", 1),
        new EnergyVar("GainEnergy", 2),
    ];

    public override int MaxUpgradeLevel => 0;

    public override bool CanBeGeneratedInCombat => false;

    /// <summary>把描述里的「下一位玩家」替换成实际的下一位玩家名。</summary>
    protected override void AddExtraArgsToDescription(LocString description)
    {
        var owner = Owner;
        var combatState = owner?.Creature?.CombatState;
        var next = owner is null || combatState is null
            ? null
            : MemoryManipulation.NextLivingPlayer(combatState.Players, owner);
        description.Add("NextPlayer", MemoryManipulation.ResolveNextPlayerLabel(next));
    }

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => Task.CompletedTask;
}
