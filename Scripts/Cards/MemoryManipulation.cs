using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Platform;
using MegaCrit.Sts2.Core.Runs;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Keywords;

namespace ComicChess.KnowledgeDemon;

/// <summary>
/// 记忆操控：所有玩家轮流二选一——丢掉记忆（自己失去1能量，下一位玩家获得2能量，自己抽1张牌）
/// 或寻回记忆（自己获得2能量、抽1张牌，下一位玩家失去1能量）。
/// 选择过程沿用原版知识恶魔的二选一演出：先播报「做出选择」，0.5 秒后依次弹选择屏，
/// 全部选完再播报「此事已成」。
/// </summary>
[RegisterCard(typeof(KnowledgeDemonCardPool))]
public sealed class MemoryManipulation : KnowledgeDemonCardModel
{
    private const int EnergyCostValue = 2;
    private const CardType TypeValue = CardType.Skill;
    private const CardRarity RarityValue = CardRarity.Uncommon;
    private const TargetType TargetTypeValue = TargetType.Self;
    private const bool ShouldShowInCardLibraryValue = true;

    private const decimal EnergyLoss = 1m;
    private const decimal EnergyGain = 2m;
    private const decimal CardsDrawn = 1m;

    private const string NextPlayerFallbackKey =
        "KNOWLEDGE_DEMON_CARD_MEMORY_MANIPULATION_NEXT_PLAYER";

    private static readonly LocString ChooseStartLine =
        new("monsters", "KNOWLEDGE_DEMON.moves.CURSE_OF_KNOWLEDGE.startLine");

    private static readonly LocString ChooseDoneLine =
        new("monsters", "KNOWLEDGE_DEMON.moves.CURSE_OF_KNOWLEDGE.doneLine");

    public override CardMultiplayerConstraint MultiplayerConstraint =>
        CardMultiplayerConstraint.MultiplayerOnly;

    public override IEnumerable<CardKeyword> CanonicalKeywords =>
        [ModKeywordRegistry.GetCardKeyword(KnowledgeDemonKeyword.Unique)];

    /// <summary>描述里的两种能量数值，用能量图标格式显示。</summary>
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new EnergyVar("LoseEnergy", (int)EnergyLoss),
        new EnergyVar("GainEnergy", (int)EnergyGain),
    ];

    public MemoryManipulation()
        : base(EnergyCostValue, TypeValue, RarityValue, TargetTypeValue, ShouldShowInCardLibraryValue)
    {
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        _ = cardPlay;

        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);

        var combatState = CombatState;
        if (combatState is null)
        {
            return;
        }

        var turnOrder = combatState.Players.ToList();
        if (turnOrder.Count == 0)
        {
            return;
        }

        // 打出者先选，之后按队伍顺序轮转，保证各客户端顺序一致。
        var startIndex = Math.Max(turnOrder.IndexOf(Owner), 0);
        var order = Enumerable.Range(0, turnOrder.Count)
            .Select(offset => turnOrder[(startIndex + offset) % turnOrder.Count])
            .Where(player => player.Creature.IsAlive)
            .ToList();

        if (order.Count == 0)
        {
            return;
        }

        TalkCmd.Play(ChooseStartLine, Owner.Creature, VfxColor.Gold, VfxDuration.Standard);
        await Cmd.Wait(0.5f);

        foreach (var player in order)
        {
            var discard = combatState.CreateCard<MemoryManipulationDiscard>(player);
            var retrieve = combatState.CreateCard<MemoryManipulationRetrieve>(player);

            var chosen = await CardSelectCmd.FromChooseACardScreen(
                choiceContext, [discard, retrieve], player);
            if (chosen is null)
            {
                continue;
            }

            var next = NextLivingPlayer(turnOrder, player);

            if (chosen is MemoryManipulationDiscard)
            {
                await PlayerCmd.LoseEnergy(EnergyLoss, player);
                if (next is not null)
                {
                    await PlayerCmd.GainEnergy(EnergyGain, next);
                }

                await CardPileCmd.Draw(choiceContext, CardsDrawn, player);
            }
            else
            {
                await PlayerCmd.GainEnergy(EnergyGain, player);
                await CardPileCmd.Draw(choiceContext, CardsDrawn, player);
                if (next is not null)
                {
                    await PlayerCmd.LoseEnergy(EnergyLoss, next);
                }
            }
        }

        TalkCmd.Play(ChooseDoneLine, Owner.Creature, VfxColor.Gold, VfxDuration.Standard);
    }

    /// <summary>按 <paramref name="turnOrder" /> 取当前玩家之后的下一个存活玩家。</summary>
    internal static Player? NextLivingPlayer(IReadOnlyList<Player> turnOrder, Player current)
    {
        var index = -1;
        for (var i = 0; i < turnOrder.Count; i++)
        {
            if (turnOrder[i] == current)
            {
                index = i;
                break;
            }
        }

        if (index < 0)
        {
            return null;
        }

        for (var offset = 1; offset < turnOrder.Count; offset++)
        {
            var candidate = turnOrder[(index + offset) % turnOrder.Count];
            if (candidate.Creature.IsAlive)
            {
                return candidate;
            }
        }

        return null;
    }

    /// <summary>
    /// 选项牌描述里「下一位玩家」的显示文本：战斗中直接显示该玩家的联机名；
    /// 取不到时退回本地化的通用称呼。
    /// </summary>
    internal static string ResolveNextPlayerLabel(Player? next)
    {
        if (next is not null)
        {
            try
            {
                var netService = RunManager.Instance?.NetService;
                if (netService is not null)
                {
                    var name = PlatformUtil.GetPlayerName(netService.Platform, next.NetId);
                    if (!string.IsNullOrWhiteSpace(name))
                    {
                        return name;
                    }
                }
            }
            catch
            {
                // 取联机名失败时退回通用称呼，不要让描述渲染崩掉。
            }
        }

        return new LocString("cards", NextPlayerFallbackKey).GetFormattedText();
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}
