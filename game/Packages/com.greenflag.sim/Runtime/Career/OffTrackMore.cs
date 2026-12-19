using System.Linq;

namespace GreenFlag.Sim
{
    // Board Q170: eleven more one-night events, some for one series only (paddock parents in karts, the promoter's midweek
    // show in late models, post-race tech once the cars are big enough to cheat). Money is written at stock car pay and
    // scales with the series like the first twelve.
    public static partial class OffTrack
    {
        static readonly Series[] NotKart = { Series.Late, Series.Stock };

        static void AddMore()
        {
            // ------------------------------------------------------------------ 13. paddock parents (karts)
            all.Add(new EventDef
            {
                Id = "parents", Name = "Paddock parents", Go = "Walk over", Only = new[] { Series.Kart },
                Who = (c, ev) => "A kart dad · the pit tent",
                Blurb = "A dad says you chopped his kid in turn 1. Half the paddock is listening.",
                WalkName = "Pack up and leave", Walk = F(respect: -2), Cost = F(respect: -1), Fumble = F(fans: -3, respect: -2), FumbleText = "Your own family has to step in. −3 Fans, −2 Respect.",
                Sit = (c, ev, o) => { var s = new Situation(); if (ev.Ctx.Dmg >= 40 && o.Skill == DSkill.Deflect) s.Dis.Add($"His kid's kart is bent ({ev.Ctx.Dmg}% damage on yours too)"); return s; },
                Weight = (c, x) => x.Dnf || x.Dmg >= 20 ? 2 : 0.8,
                Rounds =
                {
                    (c, ev) => Q("\"You put my boy in the tires! You call that racing?\"",
                        O("calm", "Talk him down", "\"Sir, let's look at it together when you've cooled off.\"", DSkill.Cool, 12, -1, -1, F(respect: 4), F(respect: -2, fans: -1), "He nods. The paddock goes back to work.", "He gets louder. So do you."),
                        O("kid", "Talk to the kid instead", "Crouch down and ask the kid what they saw.", DSkill.Peace, 11, -1, 1, F(fans: 4, respect: 2), F(respect: -1), "The kid grins and asks for an autograph.", "The kid hides behind his dad."),
                        O("video", "Show him the onboard", "Pull up the camera from your kart, frame by frame.", DSkill.Read, 13, 0, -1, F(respect: 5), F(respect: -2), "The tape says racing deal. He walks off quiet.", "The tape doesn't help you.", cost: F(fans: -1)),
                        O("ground", "Stand your ground", "\"Tell him to hold his line next time.\"", DSkill.Deflect, 14, 1, 1, F(fans: 3, mom: 1), F(respect: -3, fans: -2), "Nobody pushes you around this paddock now.", "Now you're the bad guy of the kart park.")),
                },
            });

            // ------------------------------------------------------------------ 14. post-race tech (late models, stock)
            all.Add(new EventDef
            {
                Id = "tech", Name = "Post-race tech", Go = "Go to the tech line", Only = NotKart,
                Who = (c, ev) => "Series officials · the tech line",
                Blurb = "Your car is a hair too low at the rear in post-race inspection. They want an answer before they decide on a penalty.",
                WalkName = "Take the penalty", Walk = F(money: -1500), Cost = F(money: -500), Fumble = F(money: -2000, respect: -2), FumbleText = "They add a fine for the attitude. −$2,000, −2 Respect.",
                Sit = (c, ev, o) => { var s = new Situation(); if (ev.Ctx.Top3) s.Dcl.Add(new ModLine(1, $"P{ev.Ctx.Fin}: the whole garage is watching this one")); if (c.Driver.Respect >= 60) s.L.Add(new ModLine(1, $"Garage respect {c.Driver.Respect}")); return s; },
                Weight = (c, x) => x.Top3 ? 1.5 : 0.6,
                Rounds =
                {
                    (c, ev) => Q("\"Rear's an eighth of an inch low. Talk.\"",
                        O("spring", "Blame a broken spring", "Hand them the cracked spring from the hauler.", DSkill.Contract, 12, 0, -1, F(respect: 1), F(money: -1500), "Parts failure. No penalty.", "They've seen that spring before."),
                        O("chief", "Let your crew chief explain", "Step back and let the chief do the talking.", DSkill.Crew, 11, -1, -1, F(respect: 2), F(money: -1000), "The chief knows the tech guys by name.", "The chief gets fined too."),
                        O("tape", "Ask to see their tape measure", "\"Funny, ours says it's legal.\"", DSkill.Deflect, 14, 1, 0, F(fans: 2, respect: 1), F(money: -2000, respect: -2), "They re-measure. It passes.", "They re-measure. It's lower."),
                        O("warn", "Own it and ask for a warning", "\"Our mistake. It won't happen again.\"", DSkill.Peace, 10, -1, -1, F(respect: 3), F(money: -1000), "A warning, this once.", "The rulebook says fine, so: fine.")),
                },
            });

            // ------------------------------------------------------------------ 15. the promoter's midweek show (late models)
            all.Add(new EventDef
            {
                Id = "promoter", Name = "Midweek show", Go = "Call the promoter back", Only = new[] { Series.Late },
                Who = (c, ev) => "A bullring promoter · on the phone",
                Blurb = "The promoter at a Saturday-night short track wants you to headline his Tuesday show.",
                WalkName = "Turn it down", Walk = F(fans: -1), Cost = F(respect: -1), Fumble = F(money: -800, respect: -2), FumbleText = "You wreck his show car in hot laps. −$800, −2 Respect.",
                Sit = (c, ev, o) => { var s = new Situation(); if (c.Driver.Fans >= 60) s.Adv.Add($"Fans {c.Driver.Fans}: he needs your name on the poster"); return s; },
                Weight = (c, x) => 1,
                Rounds =
                {
                    (c, ev) => Q("\"Tuesday night. Your name on the poster. What's it take?\"",
                        O("fee", "Ask for appearance money", "\"Two grand and the pit passes for my crew.\"", DSkill.Negotiate, 13, 1, -1, F(money: 2000), F(respect: -1), "He pays. Easy money.", "He finds somebody cheaper."),
                        O("free", "Do it for the fans", "\"Just give me a table for autographs.\"", DSkill.Fans, 11, -1, 1, F(fans: 6), F(fans: -1), "The line goes past the concession stand.", "It rains. Twelve people show up."),
                        O("feature", "Race his feature too", "Bring the car and race for the purse.", DSkill.Endure, 13, 0, 1, F(money: 1200, respect: 3, mom: 1), F(respect: -1), "You win the feature and the locals love you.", "The locals put you in the fence.", cost: F(money: -500))),
                },
            });

            // ------------------------------------------------------------------ 16. teammate tension
            all.Add(new EventDef
            {
                Id = "teammate", Name = "Teammate tension", Go = "Talk to your teammate",
                Who = (c, ev) => (c.Mate?.Name ?? "Your teammate") + " · your teammate",
                Blurb = "Your teammate thinks the shop is giving you the better cars.",
                WalkName = "Let the owner sort it out", Walk = F(respect: -2), Cost = F(respect: -1), Fumble = F(respect: -3), FumbleText = "It ends in shoving in the shop. −3 Respect.",
                Sit = (c, ev, o) => { var s = new Situation(); if (c.Driver.Respect >= 60 && o.Skill == DSkill.Crew) s.L.Add(new ModLine(1, $"Garage respect {c.Driver.Respect}")); return s; },
                Weight = (c, x) => c.Mate != null ? 0.8 : 0,
                Rounds =
                {
                    (c, ev) => Q("\"Funny how your car is always the one that's dialed in.\"",
                        O("share", "Share your setup notes", "\"Take my notes. Everything I've got.\"", DSkill.Crew, 11, -1, -1, F(respect: 4, mom: 1), F(respect: -1), "The shop works as one team again.", "He thinks you held something back."),
                        O("data", "Compare the data together", "Two laptops, one table, every corner.", DSkill.Read, 12, 0, -1, F(respect: 3, mom: 1), F(respect: -1), "He finds what he was missing and thanks you.", "Two hours of arguing over a graph."),
                        O("faster", "\"Maybe I'm just faster.\"", "Shrug and walk off.", DSkill.Deflect, 14, 1, 1, F(fans: 4, hype: 1), F(respect: -4), "The quote gets out. Fans love a feud.", "The whole shop takes his side."),
                        O("owner", "Take it to the owner", "\"Let's get the car numbers on paper.\"", DSkill.Contract, 13, 0, -1, F(respect: 2, money: 1000), F(respect: -2), "The owner adds a parts budget for both cars.", "The owner hates being dragged in.")),
                },
            });

            // ------------------------------------------------------------------ 17. contest winner ride-along
            all.Add(new EventDef
            {
                Id = "contest", Name = "Contest winner", Go = "Meet the winner",
                Who = (c, ev) => (c.Sponsor != null ? SeasonRules.Sponsor(c.Sponsor.Id).Name : "Your sponsor") + " sweepstakes winner",
                Blurb = "A fan won three laps in a two-seater with you. Their whole family came, and so did a camera.",
                WalkName = "Let the pace car driver take them", Walk = F(fans: -2, trust: -1), Cost = F(fans: -1), Fumble = F(fans: -3, trust: -1), FumbleText = "They climb out green. The video goes everywhere. −3 Fans, sponsor trust −1.",
                Sit = (c, ev, o) => { var s = new Situation(); if (Trust(c) >= 2 && o.Skill == DSkill.Fans) s.Adv.Add("Sponsor trust +2: they picked a fan of yours"); return s; },
                Weight = (c, x) => c.Sponsor != null ? 1 : 0.5,
                Rounds =
                {
                    (c, ev) => Q("\"I've waited my whole life for this!\"",
                        O("easy", "Talk them through it", "Easy laps, explaining every line.", DSkill.Fans, 11, -1, 1, F(fans: 4, trust: 1), F(fans: -1), "They cry on camera. Good tears.", "They wanted fast, not a tour."),
                        O("flat", "Run it flat out", "Three laps at race speed.", DSkill.Endure, 14, 1, 1, F(fans: 7, hype: 1), F(fans: -2, trust: -1), "They scream the whole way and love it.", "Too close to the wall for a fan's first ride.", cost: F(trust: -1)),
                        O("family", "Sign everything for the family", "Hats, shirts, a cast, and Grandma's purse.", DSkill.Peace, 12, -1, 1, F(fans: 5), F(fans: -1), "The family photo makes the sponsor's page.", "You run out of time before Grandma.")),
                },
            });

            // ------------------------------------------------------------------ 18. hometown morning radio
            all.Add(new EventDef
            {
                Id = "radio", Name = "Morning radio", Go = "Pick up the phone",
                Who = (c, ev) => "Hometown morning show · live on air",
                Blurb = "The morning DJs back home want you live on the phone at 6 a.m.",
                WalkName = "Sleep in", Walk = F(fans: -2), Cost = F(fans: -1), Fumble = F(fans: -4, trust: -1), FumbleText = "You say a word you can't say on the radio. −4 Fans, sponsor trust −1.",
                Sit = (c, ev, o) => { var s = new Situation(); if (ev.Ctx.Top3) s.Adv.Add($"P{ev.Ctx.Fin}: the whole town heard about it"); if (ev.Ctx.Dnf && o.Skill == DSkill.Media) s.Dis.Add("They open with the crash replay"); return s; },
                Weight = (c, x) => x.Top3 ? 1.5 : 1,
                Rounds =
                {
                    (c, ev) => Q("\"Tell the folks back home: are you gonna win this thing?\"",
                        O("yes", "\"Count on it.\"", "Promise the town a trophy.", DSkill.Media, 13, 1, 1, F(fans: 6, hype: 1), F(fans: -3, respect: -1), "The whole town is on board.", "The DJs laugh. Not with you.", cost: F(respect: -1)),
                        O("humble", "\"We'll give it everything.\"", "Keep it modest.", DSkill.Cool, 10, -1, -1, F(fans: 3, respect: 1), F(fans: -1), "Just the hometown kid they remember.", "Dead air. The DJs move on."),
                        O("plug", "Plug the sponsor", "Work the sponsor into every answer.", DSkill.Pitch, 12, 0, 1, F(trust: 1, fans: 2), F(fans: -2), "The sponsor sends a thank-you note.", "Sounds like an ad. Callers say so."),
                        O("school", "Shout out your old school", "Name every teacher who gave you detention.", DSkill.Fans, 12, -1, 1, F(fans: 6), F(fans: -1), "The school puts it on the sign out front.", "One of those teachers calls in.")),
                },
            });

            // ------------------------------------------------------------------ 19. the engineer's wild idea
            all.Add(new EventDef
            {
                Id = "idea", Name = "The engineer's wild idea", Go = "Hear the idea",
                Who = (c, ev) => "Your race engineer · the shop at midnight",
                Blurb = "Your engineer wants to try something the rulebook never thought of.",
                WalkName = "Stick with the old setup", Walk = F(), Cost = F(respect: -1), Fumble = F(money: -1500), FumbleText = "It breaks on the dyno. −$1,500 in parts.",
                Sit = (c, ev, o) => { var s = new Situation(); if (ev.Ctx.Fin > ev.Ctx.Exp && o.Skill == DSkill.Read) s.Adv.Add($"P{ev.Ctx.Fin} vs expected P{ev.Ctx.Exp}: you know exactly what the car lacked"); return s; },
                Weight = (c, x) => x.Fin > x.Exp ? 1.2 : 0.7,
                Rounds =
                {
                    (c, ev) => Q("\"Hear me out. What if we ran the right rear way softer than anybody?\"",
                        O("test", "Try it in practice", "Bolt it on for first practice and see.", DSkill.Read, 13, 0, -1, F(mom: 2), F(money: -800), "It works. You'll start next week with a jump.", "Ten laps in, the tire is gone."),
                        O("sim", "Run it on the simulator first", "Two hundred laps in the sim before anything changes.", DSkill.Endure, 11, -1, -1, F(mom: 1, respect: 2), F(), "Slower to prove, but it's real.", "The sim says no."),
                        O("send", "Put it on the car, full send", "\"If it's good, let's race it.\"", DSkill.Crew, 14, 1, 0, F(mom: 2, respect: 3), F(respect: -2, money: -800), "The shop loves a driver who trusts them.", "It costs you a set of parts and some faith.")),
                },
            });

            // ------------------------------------------------------------------ 20. breakfast with a legend
            all.Add(new EventDef
            {
                Id = "legend", Name = "Breakfast with a legend", Go = "Go to the diner",
                Who = (c, ev) => "A retired champion · the truck-stop diner",
                Blurb = "A retired champion buys you breakfast and offers one piece of advice, if you ask the right way.",
                WalkName = "Sleep through it", Walk = F(respect: -1), Cost = F(respect: -1), Fumble = F(respect: -2, fans: -2), FumbleText = "You spill coffee on his championship ring, and the story gets out. −2 Respect, −2 Fans.",
                Sit = (c, ev, o) => { var s = new Situation(); if (c.Driver.Respect >= 60) s.Adv.Add($"Garage respect {c.Driver.Respect}: he's heard good things"); return s; },
                Weight = (c, x) => c.Series == Series.Kart ? 0.5 : 0.9,
                Rounds =
                {
                    (c, ev) => Q("\"Kid, what do you want to know?\"",
                        O("lines", "Ask about the lines at the next track", "\"Where do I pass there?\"", DSkill.Read, 12, -1, -1, F(mom: 2), F(), "He draws it on a napkin. You keep the napkin.", "He tells a story about 1987 instead."),
                        O("money", "Ask how he handled the money", "\"Who do I trust with the contracts?\"", DSkill.Contract, 12, -1, -1, F(respect: 2, money: 1000), F(), "He points you to a parts deal worth having.", "His advice is thirty years old."),
                        O("fame", "Ask how he handled the fame", "\"How did you stay yourself?\"", DSkill.Cool, 11, -1, -1, F(respect: 2, fans: 2, hype: 1), F(), "He gets quiet, then tells you the truth.", "He changes the subject."),
                        O("photo", "Get a photo for your socials", "\"One picture, champ?\"", DSkill.Fans, 11, 0, 1, F(fans: 6), F(fans: -1, respect: -1), "The photo does numbers.", "He wanted breakfast, not a photo shoot.")),
                },
            });

            // ------------------------------------------------------------------ 21. sim racing stream
            all.Add(new EventDef
            {
                Id = "stream", Name = "Sim racing stream", Go = "Join the stream",
                Who = (c, ev) => "A streamer's channel · 30,000 watching",
                Blurb = "A big streamer challenges you to a race on the sim. The chat is merciless.",
                WalkName = "Say you're busy", Walk = F(fans: -2), Cost = F(fans: -1), Fumble = F(fans: -4), FumbleText = "You rage-quit on stream. It's clipped forever. −4 Fans.",
                Sit = (c, ev, o) => { var s = new Situation(); if (c.Driver.Bg == "sim" && o.Skill == DSkill.Endure) s.Adv.Add("Sim Racer: you've done this a thousand times"); return s; },
                Weight = (c, x) => 0.9,
                Rounds =
                {
                    (c, ev) => Q("\"Ten laps on my rig. Loser does whatever chat says.\"",
                        O("win", "Race to win", "Headset on. No talking.", DSkill.Endure, 13, 1, 1, F(fans: 7, hype: 1), F(fans: -3), "You win by a car length and chat loses its mind.", "A teenager beats you. Chat makes you sing."),
                        O("banter", "Play it for laughs", "Narrate your own crashes.", DSkill.Deflect, 12, -1, 1, F(fans: 6), F(fans: -2), "Best stream of the month.", "The jokes don't land in chat."),
                        O("teach", "Teach chat real racecraft", "\"Watch where I brake. Now watch where he brakes.\"", DSkill.Read, 12, 0, -1, F(fans: 4, respect: 2), F(fans: -2), "Chat calls it a masterclass.", "Chat calls it a lecture.")),
                },
            });

            // ------------------------------------------------------------------ 22. merch design
            all.Add(new EventDef
            {
                Id = "merch", Name = "Merch design meeting", Go = "Look at the designs",
                Who = (c, ev) => "The souvenir company · design meeting",
                Blurb = "The merch company wants your input on this year's shirts. Get it right and the money keeps coming.",
                WalkName = "Let them pick", Walk = F(fans: -1), Cost = F(money: -300), Fumble = F(fans: -3, money: -1000), FumbleText = "Your name is spelled wrong on 2,000 shirts. −3 Fans, −$1,000.",
                Sit = (c, ev, o) => { var s = new Situation(); if (c.Driver.Fans >= 60) s.L.Add(new ModLine(1, $"Fans {c.Driver.Fans}: anything with your name sells")); return s; },
                Weight = (c, x) => 1,
                Rounds =
                {
                    (c, ev) => Q("\"Bold, classic or funny?\"",
                        O("bold", "Go bold", "Flames, chrome, your face huge.", DSkill.Pitch, 13, 1, 1, F(money: 2500, fans: 3), F(money: -500), "Sold out by Saturday.", "Nobody wants your face that big."),
                        O("classic", "Classic number and car", "Your number, your car, clean lines.", DSkill.Read, 11, 0, -1, F(money: 1500), F(), "Steady sellers, every track.", "It looks like last year's."),
                        O("funny", "Put your catchphrase on it", "The thing you said on the radio, in big letters.", DSkill.Fans, 12, 0, 1, F(money: 2000, fans: 4), F(fans: -2), "Everybody in the stands is wearing it.", "It's funnier out loud.")),
                },
            });

            // ------------------------------------------------------------------ 23. rain delay
            all.Add(new EventDef
            {
                Id = "raindelay", Name = "Rain delay", Go = "Head to the stands",
                Who = (c, ev) => "The grandstands · a three-hour rain delay",
                Blurb = "The next race is rained out for hours, and the fans are still sitting in the stands.",
                WalkName = "Wait it out in the motorhome", Walk = F(fans: -2), Cost = F(fans: -1), Fumble = F(fans: -3, respect: -1), FumbleText = "You slip on the wet stage on live TV. −3 Fans, −1 Respect.",
                Sit = (c, ev, o) => { var s = new Situation(); if (o.Skill == DSkill.Endure) s.L.Add(new ModLine(-1, "Soaked and cold after three hours")); return s; },
                Weight = (c, x) => 0.9,
                Rounds =
                {
                    (c, ev) => Q("\"Thirty thousand fans, wet and bored. The track announcer hands you a mic.\"",
                        O("mic", "Host the delay", "Take the mic and run the show.", DSkill.Media, 13, 1, 1, F(fans: 8), F(fans: -2), "They'll remember the delay more than the race.", "The mic cuts out. Twice."),
                        O("fence", "Walk the fence signing", "Every row, every soggy program.", DSkill.Endure, 11, -1, 1, F(fans: 5, respect: 1), F(fans: -1), "You sign until your hand cramps.", "Security moves you on."),
                        O("lounge", "Talk shop in the drivers' lounge", "Coffee and gossip with the other drivers.", DSkill.Read, 12, -1, -1, F(respect: 4), F(), "You learn who's moving teams next year.", "Nobody wants to talk to the new guy.", cost: F(respect: -1))),
                },
            });
        }
    }
}
