namespace StardewCompanion;

// A trade awards the next item only after the interaction. Keep the same
// checklist key, and never reserve or promise the next item in advance.
internal sealed record IslandTrade(int Stage, string Person, string Item)
{
    internal const string Key = "story-help:130", West = "IslandWest";
    internal const string Intro = "IslandSecret_Event_BirdieIntro", Ending = "IslandSecret_Event_BirdieFinished";
    internal bool Island => Stage is 0 or 7;

    internal static IslandTrade? Read(bool begun, bool accepted, bool done, Stock stock)
    {
        if (done || begun != accepted) return null;
        IslandTrade? step = null;
        for (int stage = 1; stage <= 7; stage++)
        {
            string item = (863 + stage).ToString();
            foreach (var lot in stock.Get(item))
            {
                // Storage might belong to another farmer. Only this player's
                // actual, unambiguous quest item establishes the next step.
                if (!lot.Carried) continue;
                if (!accepted || step != null || !lot.PlainObject || !lot.QuestItem ||
                    lot.Number != 1 || lot.Quality != 0 || lot.Id != "(O)" + item) return null;
                step = new(stage, StoryRules.TradeRecipient(item)!, lot.Id);
            }
        }
        return accepted ? step : new(0, "Birdie", "");
    }

    internal bool Script(string? script)
    {
        if (string.IsNullOrEmpty(script)) return false;
        var commands = script.Split('/', StringSplitOptions.TrimEntries);
        return Stage switch
        {
            0 => commands.Contains("awardFestivalPrize memento true") && commands.Contains("addQuest 130"),
            7 => commands.Contains("removeQuest 130") && commands.Contains("awardFestivalPrize birdieReward true"),
            _ => false
        };
    }

    internal string Advice => Stage switch
    {
        0 => "On a dry day, talk to Birdie by the western shore of Ginger Island.",
        7 => "Return to the western shore of Ginger Island on a dry day. Hold the locket when you speak to Birdie.",
        3 => "Find Sandy at the Oasis in the desert. Check transport and store hours first.",
        _ => $"Find {Person} and offer the quest item. Let the conversation finish before checking your backpack."
    };

    internal Page Plan(Page guide, TravelState state, string map, int close, bool? rain,
        bool westOpen, bool interaction, bool festival, Func<Trip, Trip?> permit, string label)
    {
        if (guide.Id != Key || !guide.Hidden || guide.Subject != Subject.Secrets ||
            guide.History == History.Complete || guide.PriorCompletion || !interaction || festival ||
            close <= state.Time || map.Length == 0 || Island && (map != West || rain != false ||
                state.Origin != West && (!westOpen || !GroupStops.Island(state.Origin))) ||
            Stage != 0 && (label.Length == 0 || state.Items.Bag(Item) != 1)) return guide;
        var hint = new Trip(map, Close: close, Minutes: Island ? 20 : 10, Choice: "trade:" + Stage,
            Note: Island ? "Visit the fishing spot by the hut on the western shore." : RouteFacts.Moving);
        if (permit(hint) is not { } visit ||
            !RouteFacts.Fits(visit, state.Time, state.Gold, RouteTravel.TravelMinutes(state.Origin, map, state.Access)))
            return guide;
        string action = Stage == 0 ? "Speak to Birdie" : $"Give {label} to {Person}";
        string follow = Stage == 0 ? "Finish the conversation, then check the new quest and item." :
            Stage == 7 ? "Finish the scene and check your journal." :
            $"Finish the dialogue. Check that you received the item for {StoryRules.TradeRecipient((864 + Stage).ToString())}.";
        return guide with
        {
            Trip = visit, Action = action, Item = Item, GuideOnly = false, Place = map,
            State = state.Origin == map ? State.Now : State.Today, History = History.Incomplete,
            Hint = Stage == 0 ? "Start the trading quest" : $"Trade {Stage} of 7",
            Steps = Stage == 0 ? new[] { Advice, follow } : new[] { $"Hold {label} in your active slot.", action + ".", follow },
            Needs = Stage == 0 ? null : new[] { Acquisition.FromStock(state.Items, Item, label, 1) }
        };
    }
}
