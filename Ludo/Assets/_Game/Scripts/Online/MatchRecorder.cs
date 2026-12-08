using System;
using System.Threading.Tasks;
using UnityEngine;
using Ludo.Core;
using Ludo.Game;

namespace Ludo.Online
{
    /// <summary>
    /// Settles one online match for THIS phone: works out the result (win / loss / forfeit / disconnect loss), asks RewardRules
    /// what it is worth, records it (StatsService) and hands the result screen a MatchSummary to display. It holds no
    /// reward numbers itself and draws nothing.
    ///
    /// Whether this match is ranked comes from THIS phone's own room state (RoomService.IsRanked), not from the MatchStart
    /// the host broadcast. The id is that room's id plus the match's own part from the MatchStart (see IdFor).
    ///
    /// Only a Quick Match (ranked) changes Rank Points and can lose XP; a private room is casual (participation XP and coins).
    /// When a ranked match STARTS a provisional "disconnect loss" is written to the phone's pending list; a proper ending
    /// replaces it. So a player who cuts the connection or closes the app cannot avoid the loss.
    ///
    /// Honest note: the phone reports its own result. The trusted version (Cloud Code checking the match) is in PLAN.md.
    /// </summary>
    public sealed class MatchRecorder : IMatchSettler
    {
        const string LedgerKey = "ludo.bonus.claimed";

        readonly MatchStart plan;
        readonly int me;                 // my player number, -1 if I am not in the plan
        readonly bool ranked;
        readonly string matchId;
        readonly int fee;                // coin table entry (0 = free), from this phone's own room state
        readonly int people;             // real players at the table (the pot)
        bool finished;
        MatchSummary summary;
        int bonusCoins;

        /// <summary>Ranked wins in a row of the people at this table, as they were when the match started (filled shortly after it).</summary>
        public System.Collections.Generic.Dictionary<string, int> Streaks { get; } = new System.Collections.Generic.Dictionary<string, int>();

        async void LoadStreaks()
        {
            for (int i = 0; i < plan.seats.Length; i++)
            {
                var seat = plan.seats[i];
                if (seat.ai >= 0) continue;
                var stats = i == me ? StatsService.Mine : await StatsService.LoadOfAsync(seat.playerId);
                if (stats != null) Streaks[seat.playerId] = stats.rankedStreak;
            }
        }

        /// <summary>Is an opponent (not my Team Up partner) on a run that my win would end?</summary>
        bool CanBreakAStreak()
        {
            bool teams = RoomService.ModeFrom(plan.mode) == GameMode.TeamUp && plan.seats.Length == 4;
            for (int i = 0; i < plan.seats.Length; i++)
            {
                if (i == me || (teams && i == (me + 2) % 4)) continue;
                if (Streaks.TryGetValue(plan.seats[i].playerId ?? "", out int run) && run >= StreakRules.FlameFrom) return true;
            }
            return false;
        }

        public MatchRecorder(MatchStart plan, string myPlayerId)
        {
            this.plan = plan;
            me = Array.FindIndex(plan.seats, s => s.ai < 0 && s.playerId == myPlayerId);
            ranked = RoomService.IsRanked;
            matchId = IdFor(RoomService.RoomId, plan.matchId);
            fee = ranked ? RoomService.EntryFee : 0;
            people = Array.FindAll(plan.seats, s => s.ai < 0).Length;
            if (me >= 0 && ranked)                                    // ranked: leaving without a proper ending counts as a disconnect loss (and the entry is gone)
                PendingOutcomes.Set(MatchOutcome.From(RewardRules.Calculate(ResultKind.DisconnectLoss, MatchMode.Ranked), matchId, -fee));
            if (me >= 0 && ranked) LoadStreaks();
        }

        /// <summary>
        /// The id a result is saved under. A rematch is played in the same room, so the room alone is not enough: without the
        /// match's own part every rematch looked "already counted" and was thrown away. Commas separate the saved ids.
        /// </summary>
        public static string IdFor(string roomId, string matchPart) =>
            string.IsNullOrEmpty(matchPart) ? roomId ?? "" : (roomId ?? "") + "-" + matchPart.Replace(",", "");

        MatchMode Mode => ranked ? MatchMode.Ranked : MatchMode.Casual;

        public void AddBonusCoins(int coins) => bonusCoins += Math.Max(0, coins);

        // ---------- how the match ended ----------

        /// <summary>
        /// The match has a winner. 'byForfeit': everybody else stopped playing (left, or did not reconnect), so the winner is the
        /// last person standing. A forfeit win is only paid when this phone can prove it is online itself (otherwise a player who
        /// cuts their own connection would win by "everybody left").
        /// </summary>
        public async Task<MatchSummary> Finished(int winner, bool winnerIsPerson, bool byForfeit)
        {
            if (finished || me < 0) return summary;
            finished = true;
            bool won = winner == me;

            if (byForfeit && won && !await RoomService.ReachableAsync())
                return Settle(ResultKind.DisconnectLoss, MatchMode.Ranked, forfeitWin: false);   // my own connection is gone: I did not win anything

            // a computer that took over a seat and won: the people still playing lose nothing (the people who left were already charged)
            if (!winnerIsPerson) return Settle(ResultKind.Loss, MatchMode.Casual, false, refund: true);
            return Settle(won ? ResultKind.Win : ResultKind.Loss, Mode, byForfeit && won);
        }

        /// <summary>I left before the end (pause menu, or away too long): a forfeit in a ranked match. A dropped connection is a DisconnectLoss.</summary>
        public MatchSummary Left(ResultKind kind)
        {
            if (finished || me < 0) return summary;
            finished = true;
            if (!ranked) return null;                                 // leaving a friendly game costs nothing
            return Settle(kind, MatchMode.Ranked, false);
        }

        /// <summary>The match cannot be settled (nobody can tell who is at fault): nothing changes for anybody.</summary>
        public void Void()
        {
            if (finished) return;
            finished = true;
            if (ranked) PendingOutcomes.Remove(matchId);
        }

        // ---------- the summary ----------

        MatchSummary Settle(ResultKind kind, MatchMode mode, bool forfeitWin, bool refund = false)
        {
            var payout = RewardRules.Calculate(kind, mode);
            // the coin table: the winner takes everybody's entry; a computer that won for a player who left refunds the people still playing
            int entry = fee <= 0 || refund ? 0 : CoinTables.Result(fee, people, kind == ResultKind.Win);
            var stats = StatsService.Mine;
            long xpBefore = stats.xp;
            long xpAfter = RewardRules.ApplyXp(xpBefore, payout.Xp);
            int rankBefore = stats.rating;
            int rankAfter = mode == MatchMode.Casual ? rankBefore : RewardRules.ApplyRank(rankBefore, payout.RankPoints);

            summary = new MatchSummary
            {
                MatchId = matchId,
                Result = kind,
                Mode = mode,
                ByForfeit = forfeitWin,
                RankBefore = rankBefore, RankAfter = rankAfter,
                TierBefore = Rating.Tier(rankBefore), TierAfter = Rating.Tier(rankAfter),
                XpBefore = xpBefore, XpAfter = xpAfter,
                LevelBefore = Progression.LevelFor(xpBefore), LevelAfter = Progression.LevelFor(xpAfter),
                Coins = payout.Coins + entry + Earned(kind),
                AdBonusRank = IsBonusClaimed() ? 0 : RewardRules.AdBonus(payout)
            };
            if (mode != MatchMode.Casual && (kind == ResultKind.Win || kind == ResultKind.Loss))
                summary.WeeklyPoints = WeeklyCup.PointsFor(kind == ResultKind.Win);
            var outcome = MatchOutcome.From(payout, matchId, entry);
            outcome.coins += Earned(kind);
            if (mode == MatchMode.Ranked && kind == ResultKind.Win && !forfeitWin)
            {
                summary.Streak = stats.rankedStreak + 1;
                summary.StreakCoins = StreakRules.BonusFor(summary.Streak);
                summary.BreakerCoins = CanBreakAStreak() ? StreakRules.BreakerCoins : 0;
                int extra = summary.StreakCoins + summary.BreakerCoins;
                summary.Coins += extra;
                outcome.coins += extra;
            }
            // the weekend events: online they only ever add coins, and only to a Quick Match played to the end
            if (mode == MatchMode.Ranked && (kind == ResultKind.Win || kind == ResultKind.Loss))
            {
                int extra = 0;
                if (WeekendEvents.IsOn(WeekendKind.DoubleCoins, DateTime.UtcNow)) extra += payout.Coins;
                if (kind == ResultKind.Win && WeekendEvents.IsOn(WeekendKind.FeaturedMode, DateTime.UtcNow)
                    && RoomService.ModeFrom(plan.mode) == WeekendEvents.FeaturedModeOf(DateTime.UtcNow)) extra += WeekendEvents.FeaturedCoins;
                summary.Coins += extra;
                outcome.coins += extra;
            }
            _ = StatsService.RecordAsync(outcome);                                         // replaces the provisional loss
            return summary;
        }

        /// <summary>Coins earned inside the match count only when the match is played to its end.</summary>
        int Earned(ResultKind kind) => kind == ResultKind.Win || kind == ResultKind.Loss ? bonusCoins : 0;

        // ---------- the optional rewarded-ad bonus (Rank Points only, once per match) ----------

        bool IsBonusClaimed() => BonusLedger.Parse(PlayerPrefs.GetString(LedgerKey, "")).IsClaimed(matchId);

        /// <summary>
        /// Call ONLY after the ads SDK confirmed the reward. Adds the bonus Rank Points once for this match; a second call does
        /// nothing (a duplicate callback cannot pay twice). Returns the updated summary.
        /// </summary>
        public MatchSummary ClaimAdBonus()
        {
            if (summary == null || !summary.CanOfferAd) return summary;
            var ledger = BonusLedger.Parse(PlayerPrefs.GetString(LedgerKey, ""));
            if (!ledger.TryClaim(matchId)) return summary;
            PlayerPrefs.SetString(LedgerKey, ledger.Serialize());
            PlayerPrefs.Save();

            int bonus = summary.AdBonusRank;
            summary.RankAfter += bonus;
            summary.TierAfter = Rating.Tier(summary.RankAfter);
            summary.AdBonusClaimed = true;
            _ = StatsService.AddRankBonusAsync(bonus);
            return summary;
        }
    }
}
