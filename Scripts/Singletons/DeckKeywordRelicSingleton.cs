using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Models;

namespace ComicChess.KnowledgeDemon;

/// <summary>
/// 战斗开始时，若某位玩家的牌库里有带「藏书库 / 记录 / 具象 / 抉择 / 独一」标签的牌，
/// 就给该玩家一份临时的认知容器，让他的记录同样进入自己的藏书库。
/// </summary>
[RegisterSingleton]
public sealed class DeckKeywordRelicSingleton : HookedSingletonModel
{
    public DeckKeywordRelicSingleton()
        : base(HookType.Combat)
    {
    }

    public override async Task BeforeCombatStart()
    {
        if (CurrentRunState is not RunState runState)
        {
            return;
        }

        foreach (var player in runState.Players)
        {
            if (BookLibraryUtility.PlayerHasBookLibraryRelic(player))
            {
                continue;
            }

            var hasTaggedCard = false;
            foreach (var card in player.Deck.Cards)
            {
                KnowledgeDemonCardTag.ApplyTo(card);
                if (KnowledgeDemonCardTag.HasLibraryTag(card))
                {
                    hasTaggedCard = true;
                    break;
                }
            }

            if (!hasTaggedCard)
            {
                continue;
            }

            var temporaryRelic = ModelDb.Relic<CognitionVesselRelic>().ToMutable();
            temporaryRelic.IsWax = true;
            await RelicCmd.Obtain(temporaryRelic, player);
        }
    }
}
