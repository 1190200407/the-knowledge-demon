using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Interop.AutoRegistration;

namespace ComicChess.KnowledgeDemon;

[RegisterPower]
public sealed class HearBothSidesPower : KnowledgeDemonPowerModel
{
    private sealed class Data
    {
        public Player? Caster;
    }

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    protected override object InitInternalData() => new Data();

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        _ = cardSource;
        GetInternalData<Data>().Caster = applier?.Player;
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (Amount < 1)
        {
            return;
        }

        if (Owner.Player is not { } owner || cardPlay.Card.Owner != owner)
        {
            return;
        }

        if ((GetInternalData<Data>().Caster ?? Applier?.Player) is not { } caster)
        {
            return;
        }

        Flash();
        await BookLibraryCmd.RecordToLibrary(choiceContext, caster, cardPlay.Card, 1, cardOwner: caster);
        await PowerCmd.Decrement(this);
    }
}
