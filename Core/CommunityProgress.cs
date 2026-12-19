namespace StardewCompanion;

internal enum CommunityStep { None, Introduction, Tablet, MailTomorrow, Mailbox, Wizard, Celebration, JojaCelebration, Store }

internal static class CommunityProgress
{
    internal const string FromBusStop = "Walk east into town from the Bus Stop.";
    internal static readonly Trip Introduction = new("Town", 800, RouteFacts.SceneDeadline(1300),
        RouteFacts.SceneMinutes, "event:Town", Note: FromBusStop);
    internal static readonly Trip Wizard = new("WizardHouse", 600, RouteFacts.SceneDeadline(2250),
        RouteFacts.SceneMinutes, "event:WizardHouse", Note: RouteFacts.Scene);

    // The door and completed rooms belong to the farm. Reading the note and
    // learning its language are individual player milestones.
    public static CommunityStep Next(bool joja, bool membershipPending, bool projectsDone, bool restored,
        bool ceremony, bool storeOpen, bool theater, Func<string, bool> hostMail, Func<string, bool> hostSeen,
        Func<string, bool> received, Func<string, bool> queued, Func<string, bool> inbox, Func<string, bool> quest)
    {
        if (membershipPending) return CommunityStep.None;
        if (joja) return projectsDone && !hostSeen("502261") ? CommunityStep.JojaCelebration : CommunityStep.None;
        if (theater) return CommunityStep.None;
        if (restored && !ceremony) return CommunityStep.Celebration;
        if (ceremony && !storeOpen) return CommunityStep.None;
        if (received("canReadJunimoText")) return CommunityStep.None;
        if (received("wizardJunimoNote") || quest("1")) return CommunityStep.Wizard;
        if (inbox("wizardJunimoNote")) return CommunityStep.Mailbox;
        if (queued("wizardJunimoNote")) return CommunityStep.MailTomorrow;
        // Opening a note again requeues the summons if an old save lost the letter.
        if (received("seenJunimoNote")) return ceremony ? CommunityStep.Store : CommunityStep.Tablet;
        if (ceremony) return CommunityStep.Store;
        if (hostMail("ccDoorUnlock") || quest("26")) return CommunityStep.Tablet;
        return hostSeen("611439") ? CommunityStep.None : CommunityStep.Introduction;
    }

    public static State Timing(CommunityStep step, bool host, uint played, int time, bool? raining, bool festival)
    {
        if (step == CommunityStep.Mailbox) return State.Now;
        if (step == CommunityStep.MailTomorrow) return State.Reference;
        if (festival) return State.Blocked;
        if (step is CommunityStep.Introduction or CommunityStep.Celebration or CommunityStep.JojaCelebration)
        {
            if (!host || raining != false) return State.Blocked;
            if (step == CommunityStep.Introduction)
                return played <= 4 || time > 1300 ? State.Blocked : time < 800 ? State.Today : State.Now;
            return State.Today;
        }
        if (step == CommunityStep.Wizard) return Rules.Window(time, 600, 2300);
        return step == CommunityStep.None ? State.Reference : State.Today;
    }

    public static bool CanDonate(bool known, bool readable, bool extra, bool restored, bool storeOpen, bool theater,
        int? required, int finished) =>
        known && readable && (extra ? storeOpen && !theater : !restored && required <= finished);

    public static bool CanOrder(bool member, bool busy, int? money, int price, int time, bool festival) =>
        member && !busy && money >= price && time < 2200 && !festival;

    // The development route's final purchase queues ccMovieTheater for the
    // whole farm. The project remains in the catalogue after the offer ends.
    public static (State state, History history, string detail)? Theater(bool sawCeremony, bool built,
        bool ordered, int? funds)
    {
        if (built) return (State.Reference, History.Complete, "The movie theater is built.");
        if (ordered) return (State.Reference, History.Unknown, "Already funded. Check after construction.");
        if (!sawCeremony) return null;
        return Conditions.Project(500000, funds, false, false);
    }
}
