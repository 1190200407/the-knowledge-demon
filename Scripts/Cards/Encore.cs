using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using STS2RitsuLib.Interop.AutoRegistration;

namespace ComicChess.KnowledgeDemon;

/// <summary>
/// 记忆库：所有玩家从各自的手牌中选择1张牌，复制1张加入其手牌。消耗。
/// 多人专属。
/// </summary>
[RegisterCard(typeof(KnowledgeDemonCardPool))]
public sealed class Encore : KnowledgeDemonCardModel
{
    private const int EnergyCostValue = 1;
    private const CardType TypeValue = CardType.Skill;
    private const CardRarity RarityValue = CardRarity.Uncommon;
    private const TargetType TargetTypeValue = TargetType.Self;
    private const bool ShouldShowInCardLibraryValue = true;

    public override CardMultiplayerConstraint MultiplayerConstraint =>
        CardMultiplayerConstraint.MultiplayerOnly;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    public Encore()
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

        // 打出者排在最前，其余玩家按队伍顺序，保证所有客户端顺序一致。
        var players = combatState.PlayerCreatures
            .Where(creature => creature.IsAlive && creature.Player is not null)
            .Select(creature => creature.Player!)
            .Distinct()
            .OrderByDescending(player => player == Owner)
            .ToList();

        if (players.Count == 0)
        {
            return;
        }

        var prefs = new CardSelectorPrefs(SelectionScreenPrompt, 1);

        // 同时选择：所有玩家的选择屏一起弹出。
        //
        // 不能直接用 choiceContext 并发调用 FromHand：那张 context 一次只能承载一个未完成的选择，
        // 第一次 SignalPlayerChoiceBegun 会让动作进入 GatheringPlayerChoice，第二次再暂停就会抛异常，
        // 只能等第一个玩家选完、动作恢复后才能问下一个——也就是串行。
        //
        // 换成不暂停动作队列的 BlockingPlayerChoiceContext 后，每次 FromHand 之间互不阻塞：
        // 各玩家各自 ReserveChoiceId（同步层按玩家分别记录，互不影响），本地玩家弹自己的手牌选择屏，
        // 远程玩家则等待其客户端上同样的调用返回结果。所有请求在同一时刻发出，全部到齐后统一复制。
        var blockingContext = new BlockingPlayerChoiceContext();
        var selections = await Task.WhenAll(players.Select(player =>
            CardSelectCmd.FromHand(blockingContext, player, prefs, null, this)));

        for (var i = 0; i < players.Count; i++)
        {
            foreach (var chosen in selections[i])
            {
                // 复制一张并加入该玩家当前所在的牌堆（此处即手牌）。
                await BookLibraryCmd.DuplicateCardToCurrentPile(players[i], chosen, CardPilePosition.Bottom);
            }
        }
    }

    protected override void OnUpgrade()
    {
        RemoveKeyword(CardKeyword.Exhaust);
    }
}
