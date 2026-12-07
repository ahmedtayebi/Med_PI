using Officina.Core.Domain;

namespace Officina.Core.Mock;

/// <summary>Turns insights into a ranked queue of verbs for today.</summary>
public static class ActionPlanner
{
    /// <summary>Minimum dinars at stake for an item to deserve a place in today's queue.</summary>
    public const decimal MinStake = 600m;

    public static List<ActionItem> Candidates(MockBackend b)
    {
        var items = new List<ActionItem>();
        var today = b.World.Today;

        // 1. Lots that will expire unsold.
        foreach (var x in b.ExpiringLots(MockBackend.ExpiryHorizonDays))
        {
            if (x.UnitsAtRisk == 0 || x.DaysLeft < 0 || x.ValueAtRisk < MinStake)
            {
                continue;
            }

            var daysLeft = x.Recommended == ActionKind.ReturnToWholesaler ? x.ReturnDaysLeft : Math.Max(0, x.DaysLeft);
            var prefix = x.Recommended switch
            {
                ActionKind.ReturnToWholesaler => "ret",
                ActionKind.Promote => "promo",
                _ => "trf",
            };
            items.Add(new ActionItem
            {
                Id = $"{prefix}-lot-{x.Lot.Id}",
                Kind = x.Recommended,
                Source = RiskSource.Expiry,
                Stake = x.ValueAtRisk,
                DaysLeft = daysLeft,
                ProductId = x.Product.Id,
                LotId = x.Lot.Id,
                WholesalerId = x.Wholesaler.Id,
                Quantity = x.UnitsAtRisk,
                Score = Score(x.ValueAtRisk, daysLeft),
                Product = x.Product,
                BatchNumber = x.Lot.BatchNumber,
                Expiry = x.Lot.Expiry,
                WholesalerName = x.Wholesaler.Name,
                ReturnUntil = x.Returnable ? today.AddDays(x.ReturnDaysLeft) : null,
            });
        }

        // 2. Dormant stock (lots not already queued above).
        var queuedLots = items.Where(i => i.LotId is not null).Select(i => i.LotId!.Value).ToHashSet();
        foreach (var d in b.Dormant(MockBackend.DormantDays))
        {
            var lots = b.LiveLots(d.Product.Id).Where(l => !queuedLots.Contains(l.Id) && l.Expiry > today).ToList();
            var value = lots.Sum(l => l.Quantity * d.Product.Cost);
            if (lots.Count == 0 || value < MinStake)
            {
                continue;
            }

            var nearest = lots.Min(l => l.Expiry);
            var daysLeft = Math.Max(0, nearest.DayNumber - today.DayNumber);
            var prefix = d.Recommended switch
            {
                ActionKind.ReturnToWholesaler => "ret",
                ActionKind.Promote => "promo",
                _ => "trf",
            };
            items.Add(new ActionItem
            {
                Id = $"{prefix}-prod-{d.Product.Id}",
                Kind = d.Recommended,
                Source = RiskSource.Dormant,
                Stake = Math.Round(value, 2),
                DaysLeft = daysLeft,
                ProductId = d.Product.Id,
                WholesalerId = lots[0].WholesalerId,
                Quantity = lots.Sum(l => l.Quantity),
                Score = Score(value, daysLeft) * 0.8, // less urgent than an expiry date
                Product = d.Product,
                Expiry = nearest,
                WholesalerName = b.World.Wholesaler(lots[0].WholesalerId).Name,
                LastSale = d.LastSale,
            });
        }

        // 3. Late claims: one chase per payer.
        var open = b.OpenClaims().ToList();
        foreach (var group in open.Where(c => MockBackend.StatusAt(c, today) == ClaimStatus.Late).GroupBy(c => c.Payer))
        {
            var stake = group.Sum(c => b.ClaimAtRisk(c, today));
            var oldest = group.Min(c => c.SubmittedOn);
            var overdue = today.DayNumber - oldest.DayNumber - MockBackend.LateAfterDays;
            items.Add(new ActionItem
            {
                Id = $"chase-{group.Key.ToString().ToLowerInvariant()}",
                Kind = ActionKind.ChaseClaims,
                Source = RiskSource.Claims,
                Stake = Math.Round(stake, 2),
                DaysLeft = 0,
                BatchId = string.Join(',', group.Select(c => c.Id)),
                Quantity = group.Count(),
                Score = Score(stake, 7) * (1 + (overdue / 60.0)),
                Payer = group.Key,
                OldestSubmitted = oldest,
            });
        }

        // 4. Rejected batches: one correction per batch, main reason shown.
        foreach (var c in open.Where(c => MockBackend.StatusAt(c, today) == ClaimStatus.Rejected))
        {
            var main = c.Rejections.OrderByDescending(r => r.Amount).First();
            var age = today.DayNumber - (c.PaidOn ?? today).DayNumber;
            var daysLeft = Math.Max(0, 60 - age); // correction window after notification
            items.Add(new ActionItem
            {
                Id = $"resub-{c.Id}",
                Kind = ActionKind.ResubmitClaim,
                Source = RiskSource.Claims,
                Stake = c.AmountRejected,
                DaysLeft = daysLeft,
                BatchId = c.Id,
                Quantity = c.Rejections.Sum(r => r.InvoiceCount),
                Reason = main.Reason,
                Score = Score(c.AmountRejected, daysLeft),
                Payer = c.Payer,
                OldestSubmitted = c.SubmittedOn,
            });
        }

        // 5. Imminent stock-outs: one order per wholesaler, before its cut-off.
        foreach (var group in b.ReorderSuggestions().Where(r => r.Urgent).GroupBy(r => r.Wholesaler.Id))
        {
            var lines = group.ToList();
            var lost = lines.Sum(l => l.LostMarginPerDay * (decimal)Math.Max(1, l.LeadTimeDays));
            items.Add(new ActionItem
            {
                Id = $"order-w-{group.Key}",
                Kind = ActionKind.Reorder,
                Source = null,
                Stake = Math.Round(lost, 2),
                DaysLeft = 0,
                WholesalerId = group.Key,
                Quantity = lines.Count,
                Score = Score(lost, 1),
                WholesalerName = lines[0].Wholesaler.Name,
                CutoffHour = lines[0].Wholesaler.CutoffHour,
            });
        }

        return items;
    }

    /// <summary>Stake weighted by urgency: close deadlines weigh up to three times more.</summary>
    public static double Score(decimal stake, int daysLeft) =>
        (double)stake * (1 + (2 * Math.Exp(-Math.Max(0, daysLeft) / 21.0)));

    /// <summary>Top items with variety: repeated kinds are progressively discounted.</summary>
    public static List<ActionItem> Rank(IEnumerable<ActionItem> candidates, int max)
    {
        var pool = candidates.OrderByDescending(c => c.Score).ToList();
        var picked = new List<ActionItem>();
        var kindCount = new Dictionary<ActionKind, int>();
        while (picked.Count < max && pool.Count > 0)
        {
            var best = 0;
            var bestScore = double.MinValue;
            for (var i = 0; i < Math.Min(pool.Count, 60); i++)
            {
                var s = pool[i].Score * Math.Pow(0.62, kindCount.GetValueOrDefault(pool[i].Kind));
                if (s > bestScore)
                {
                    bestScore = s;
                    best = i;
                }
            }

            var item = pool[best];
            pool.RemoveAt(best);
            picked.Add(item);
            kindCount[item.Kind] = kindCount.GetValueOrDefault(item.Kind) + 1;
        }

        return picked;
    }

    /// <summary>Applies an action's effect to the backend state. Returns an undo delegate.</summary>
    public static Action Apply(MockBackend b, ActionItem item)
    {
        var undo = new List<Action>();
        switch (item.Kind)
        {
            case ActionKind.ReturnToWholesaler or ActionKind.Promote or ActionKind.Transfer when item.LotId is { } lot:
                if (b.ResolvedLots.Add(lot))
                {
                    undo.Add(() => b.ResolvedLots.Remove(lot));
                }

                break;
            case ActionKind.ReturnToWholesaler or ActionKind.Promote or ActionKind.Transfer when item.ProductId is { } pid:
                if (b.ResolvedProducts.Add(pid))
                {
                    undo.Add(() => b.ResolvedProducts.Remove(pid));
                }

                break;
            case ActionKind.ChaseClaims or ActionKind.ResubmitClaim when item.BatchId is not null:
                foreach (var id in item.BatchId.Split(','))
                {
                    if (b.ResolvedBatches.Add(id))
                    {
                        undo.Add(() => b.ResolvedBatches.Remove(id));
                    }
                }

                break;
            case ActionKind.Reorder when item.WholesalerId is { } w:
                IEnumerable<int> ids = item.ProductId is { } single
                    ? [single]
                    : b.ReorderSuggestions().Where(r => r.Urgent && r.Wholesaler.Id == w).Select(r => r.Product.Id).ToList();
                foreach (var id in ids)
                {
                    if (b.OrderedProducts.Add(id))
                    {
                        undo.Add(() => b.OrderedProducts.Remove(id));
                    }
                }

                break;
        }

        return () =>
        {
            foreach (var u in undo)
            {
                u();
            }
        };
    }
}
