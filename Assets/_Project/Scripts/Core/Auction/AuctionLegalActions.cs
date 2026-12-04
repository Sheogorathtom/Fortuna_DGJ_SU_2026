using System.Collections.Generic;
using System.Linq;

namespace Fortuna.Core.Auction
{
    /// <summary>
    /// Все разрешённые сейчас команды участника, чьего решения ждёт аукцион. Для бота, подсказок UI и fuzz-тестов.
    /// Каждая команда дополнительно проверяется движком, поэтому список совпадает с тем, что примет Execute.
    /// </summary>
    public static class AuctionLegalActions
    {
        public static List<IAuctionCommand> Enumerate(AuctionEngine engine)
        {
            var state = engine.State;
            var result = new List<IAuctionCommand>();
            if (!state.IsStarted || state.IsOver || state.LotMode == LotMode.None) return result;

            var me = state.ToAct;
            result.Add(new PassCommand(me));
            if (state.LotMode == LotMode.FreeChoice)
            {
                result.Add(PlaceBidCommand.TakeFree(me));
            }
            else
            {
                int from = System.Math.Max(state.CurrentBid + 1, engine.Rules.MinOpeningBid);
                for (int amount = from; amount <= state.Get(me).Coins; amount++)
                    result.Add(new PlaceBidCommand(me, amount));
            }
            return result.Where(c => engine.Validate(c).IsValid).ToList();
        }
    }
}
