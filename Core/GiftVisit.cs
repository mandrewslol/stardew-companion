namespace StardewCompanion;

internal sealed record GiftRecipient(string Key, string Name, Trip Visit, bool Birthday, string[] Loves, string[] Likes);

internal sealed record GiftVisit(string Key, string Name, Trip Visit, string Item, bool Loved)
{
    internal const string Order = "QiChallenge7";
    internal const string Guide = "\nEnable Relationships and choose people in F8 for gift directions. Check their location, gift limits and your supplies.";
    internal static bool Counter(int current, int target) => target == 50 && current is >= 0 and < 50;

    // Do not treat a category, tag, proposal, trade or special tea as a
    // regular personal favorite. The scanner also checks the object record.
    internal static bool Ordinary(string id) => id.StartsWith("(O)", StringComparison.Ordinal) &&
        id.Length > 3 && id[3] != '-' && id is not ("(O)458" or "(O)460" or "(O)808" or "(O)StardropTea" or
            "(O)864" or "(O)865" or "(O)866" or "(O)867" or "(O)868" or "(O)869" or "(O)870");

    private sealed record Option(Lot Lot, int Walk, bool Loved);
    private sealed record Candidate(GiftRecipient Person, Option[] Options);

    // Keep one capacity per observed stack. Reassign a flexible person's
    // gift when it makes another visit possible without losing the first.
    internal static IEnumerable<GiftVisit> Match(IEnumerable<GiftRecipient> people, TravelState state, bool requireLove)
    {
        IEnumerable<Option> Options(GiftRecipient person)
        {
            if (person.Visit.BeforeLeaving && person.Visit.Map != state.Origin) yield break;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in requireLove ? person.Loves : person.Loves.Concat(person.Likes))
            {
                if (!Ordinary(id) || !seen.Add(id)) continue;
                var lots = state.Items.Get(id).Where(l => RouteBudget.Usable(l, state.Origin, "")).ToArray();
                if (lots.Any(l => !l.PlainObject || l.QuestItem || l.Number <= 0)) continue;
                foreach (var lot in lots)
                {
                    // Reassigning a carried gift must not introduce a chest
                    // detour through a door that no longer permits entry.
                    if (person.Visit.BeforeLeaving && !lot.Carried) continue;
                    int walk = lot.Carried ? RouteTravel.TravelMinutes(state.Origin, person.Visit.Map, state.Access) :
                        RouteTravel.TravelMinutes(state.Origin, lot.Location, state.Access) + RouteTravel.PickupMinutes +
                        RouteTravel.TravelMinutes(lot.Location, person.Visit.Map, state.Access);
                    if (state.Origin == person.Visit.Map && (lot.Carried || lot.Location == state.Origin))
                        walk += NpcMeeting.Walk(null, person.Visit, true);
                    if (RouteFacts.Fits(person.Visit, state.Time, null, walk))
                        yield return new(lot, walk, requireLove || person.Loves.Contains(id));
                }
            }
        }
        var candidates = people.Select(p => new Candidate(p, Options(p).OrderBy(o => o.Walk)
                .ThenByDescending(o => o.Loved).ThenByDescending(o => o.Lot.Number)
                .ThenBy(o => o.Lot.Id, StringComparer.Ordinal).ToArray()))
            .Where(c => c.Options.Length != 0).OrderByDescending(c => c.Person.Birthday)
            .ThenBy(c => c.Options[0].Walk).ThenBy(c => c.Person.Visit.Close)
            .ThenBy(c => c.Person.Key, StringComparer.Ordinal).ToArray();
        var assigned = new Dictionary<Lot, List<Candidate>>(ReferenceEqualityComparer.Instance);
        var chosen = new Dictionary<string, Option>(StringComparer.Ordinal);
        bool Assign(Candidate candidate, HashSet<Lot> used)
        {
            foreach (var option in candidate.Options)
            {
                if (used.Contains(option.Lot)) continue;
                if (!assigned.TryGetValue(option.Lot, out var users)) assigned.Add(option.Lot, users = new());
                if (users.Count >= option.Lot.Number) continue;
                users.Add(candidate);
                chosen[candidate.Person.Key] = option;
                return true;
            }
            foreach (var option in candidate.Options)
            {
                if (!used.Add(option.Lot)) continue;
                var users = assigned[option.Lot];
                for (int i = users.Count - 1; i >= 0; i--)
                {
                    if (!Assign(users[i], used)) continue;
                    users[i] = candidate;
                    chosen[candidate.Person.Key] = option;
                    return true;
                }
            }
            return false;
        }
        foreach (var c in candidates) Assign(c, new(ReferenceEqualityComparer.Instance));
        foreach (var c in candidates.Where(c => chosen.ContainsKey(c.Person.Key))
                     .OrderByDescending(c => c.Person.Birthday).ThenBy(c => chosen[c.Person.Key].Walk))
        {
            var option = chosen[c.Person.Key];
            yield return new(c.Person.Key, c.Person.Name, c.Person.Visit, option.Lot.Id, option.Loved);
        }
    }

    private bool Accepts(Page page) => page.Subject switch
    {
        Subject.Journal => page.Id == "quest:25" || Loved && page.Id.StartsWith("order:" + Order + ".", StringComparison.Ordinal) &&
            page.Current is int current && page.Target is int target && Counter(current, target),
        Subject.People => page.Id == "person:" + Key,
        Subject.Calendar => page.Id == "birthday:" + Key && page.Days == 0,
        _ => false
    };

    internal Page Project(Page page, Requirement need)
    {
        if (!Accepts(page) || page.Hidden || page.History == History.Complete || page.PriorCompletion ||
            page.Locked != "" || page.Uncertain != "" || page.Days > 0 || page.Remaining != 0 ||
            !Ordinary(Item) || need.Id != Item || need is not { Quantity: 1, Missing: 0, Fresh: false, Pool: null, Quality: 0, LotLabel: "" } ||
            Visit.Choice != "social:" + Key || Visit.Note != RouteFacts.Moving) return page;
        string action = $"Give {Name} {need.Label}";
        string progress = page.Subject == Subject.Journal && page.Target == 50 ? $" • {page.Current}/50" : "";
        string bring = need.Bag > 0 ? $"Bring one {need.Label}." : $"Pick up one {need.Label} from storage.";
        return page with
        {
            Gift = this, Trip = Visit, Place = Visit.Map, Item = Item, Relationships = new[] { Key },
            State = State.Today, History = History.Incomplete, GuideOnly = false, Action = action,
            Hint = (page.Subject == Subject.Journal ? page.Title : page.Subject == Subject.Calendar ? "Birthday" :
                Loved ? "Loved gift" : "Liked gift") + progress, Needs = new[] { need },
            Steps = new[] { bring, $"Check {Name}'s current location and gift limit.", action + ".",
                "Check your journal and friendship record after giving the gift." },
            Body = page.Body.Replace(Guide, "") + "\n" + action + "." + progress,
            Links = (page.Links ?? Array.Empty<string>()).Concat(new[] { "person:" + Key, "item:" + Item })
                .Where(link => link != page.Id).Distinct().ToArray()
        };
    }

    internal bool Verified(Page p) => Accepts(p) && p.Gift == this && p.Trip == Visit && p.Item == Item &&
        p.Relationships is { Length: 1 } && p.Relationships[0] == Key && p.Needs is { Length: 1 } &&
        p.Needs[0] is { Quantity: 1, Missing: 0, Fresh: false, Pool: null, Quality: 0, LotLabel: "" } need &&
        need.Id == Item && RouteFacts.Candidate(p);
}
