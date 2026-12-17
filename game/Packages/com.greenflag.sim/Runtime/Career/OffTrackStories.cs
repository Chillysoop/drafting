using System.Collections.Generic;
using System.Linq;

namespace GreenFlag.Sim
{
    // Board Q170: four stories told over several races. The opener is drawn like any event (only while no other story is
    // running, and each story comes once a career). Each later part comes 2 or 3 races after the last one, at the next
    // open off-track night (into next season if it must). How the earlier parts went changes the question you face and
    // adds +1 or −1 to every check of the later parts. Walking away from any part ends the story.
    public static partial class OffTrack
    {
        static readonly List<StoryDef> stories = new List<StoryDef>();
        public static IReadOnlyList<StoryDef> Stories => stories;

        public static StoryDef StoryById(string id)
        {
            foreach (var s in stories) if (s.Id == id) return s;
            throw new KeyNotFoundException("No story " + id);
        }

        /// <summary>The story so far is even or better.</summary>
        static bool Good(Career c, OffTrackEvent ev) => (c.StoryOf(ev)?.Score ?? 0) >= 0;
        static string Foe(Career c, OffTrackEvent ev) => c.StoryOf(ev)?.Who ?? "The 14";
        public const string HomeTrack = "Dutch Creek Speedway";

        static void Part(string story, int part, EventDef e) { e.Story = story; e.Part = part; all.Add(e); }

        static void AddStories()
        {
            // ================================================================== the factory call (late models, stock)
            stories.Add(new StoryDef { Id = "factory", Name = "The factory call", Parts = new[] { "factory1", "factory2", "factory3" }, Blurb = "A car maker's scout, a day at their tech center, and their offer." });
            Part("factory", 0, new EventDef
            {
                Id = "factory1", Name = "A factory scout", Go = "Shake his hand", Only = NotKart,
                Who = (c, ev) => "A car maker's scout · at your hauler",
                Blurb = "A scout from one of the car makers has been watching your laps. It could be the start of something (story, part 1 of 3).",
                WalkName = "Brush him off", Walk = F(), Cost = F(respect: -1), Fumble = F(respect: -2), FumbleText = "You call his company by a rival brand's name. −2 Respect.",
                Weight = (c, x) => x.Top3 || x.Big ? 2 : 0.6,
                Rounds =
                {
                    (c, ev) => Q("\"We've been watching. Why should the factory care about you?\"",
                        O("laps", "Talk about your laps", "Lap times, tire falloff, where you gain.", DSkill.Read, 12, 0, -1, F(respect: 2), F(), "He writes it all down.", "He's heard it from every driver."),
                        O("brand", "Talk about the brand", "\"My granddad drove one of yours.\"", DSkill.Pitch, 13, 0, 1, F(fans: 2, trust: 1), F(), "He likes a driver who sells cars.", "He can tell you looked it up."),
                        O("hungry", "\"Because I'm hungrier.\"", "Look him in the eye.", DSkill.Media, 13, 1, 1, F(hype: 1, fans: 2), F(respect: -1), "He smiles. \"We'll call you.\"", "He's heard that line before.")),
                },
            });
            Part("factory", 1, new EventDef
            {
                Id = "factory2", Name = "Factory tech center", Go = "Drive to the tech center",
                Who = (c, ev) => "The car maker's tech center · simulator day",
                Blurb = "The factory brought you in to drive their simulator and meet their engineers. They are taking notes (story, part 2 of 3).",
                WalkName = "Cancel the visit", Walk = F(respect: -2), Cost = F(respect: -1), Fumble = F(respect: -2), FumbleText = "You crash their million-dollar simulator. Twice. −2 Respect.",
                Rounds =
                {
                    (c, ev) => Q(Good(c, ev) ? "\"The scout says you're the real thing. Show us.\"" : "\"The scout wasn't sure about you. Convince the engineers.\"",
                        O("pace", "Go for raw pace", "Qualifying laps, every one on the limit.", DSkill.Endure, 13, 1, 0, F(mom: 1, respect: 2), F(respect: -1), "Top of their board.", "You keep spinning the sim car."),
                        O("feedback", "Give detailed feedback", "Corner by corner, what the car does.", DSkill.Read, 12, 0, -1, F(respect: 3), F(), "The engineers fight over who gets your notes.", "They nod politely.")),
                    (c, ev) => Q("\"Last thing. Marketing wants a word.\"",
                        O("shoot", "Do the photo shoot", "Fire suit, their logo, big smile.", DSkill.Media, 12, 0, 1, F(fans: 3), F(), "They want you in the catalogue.", "You blink in every shot."),
                        O("quiet", "Keep it about racing", "\"I'm here to drive.\"", DSkill.Cool, 11, -1, -1, F(respect: 2), F(), "The racing director likes that.", "Marketing doesn't.")),
                },
            });
            Part("factory", 2, new EventDef
            {
                Id = "factory3", Name = "The factory offer", Go = "Hear the offer",
                Who = (c, ev) => "The car maker's racing director",
                Blurb = "The factory wants you in its development program. How you handle this sets the terms (story, part 3 of 3).",
                WalkName = "Turn it down", Walk = F(), Cost = F(respect: -1), Fumble = F(respect: -3), FumbleText = "You insult their last champion by name. −3 Respect.",
                Rounds =
                {
                    (c, ev) => Q(Good(c, ev) ? "\"We want you in the program. What do you need?\"" : "\"We have one spot left. Tell us why it's yours.\"",
                        O("parts", "Ask for factory parts", $"\"A factory {(LowCar(c) == "power" ? "engine" : "chassis")} in my car.\"", DSkill.Negotiate, 14, 1, -1, F(clause: LowCar(c)), F(), "Written in: factory parts on your car.", "\"Parts go to our own teams.\""),
                        O("cash", "Ask for a development bonus", "\"Pay me to test for you.\"", DSkill.Negotiate, 13, 1, -1, F(money: 5000), F(), "A check for the development work.", "\"We don't pay for potential.\""),
                        O("loyal", "\"Just put me in your car.\"", "No demands. You're in.", DSkill.Peace, 11, -1, -1, F(money: 2500, respect: 3), F(), "They respect it and pay you anyway.", "They take you at your word.")),
                },
            });

            // ================================================================== the documentary
            stories.Add(new StoryDef { Id = "doc", Name = "The documentary", Parts = new[] { "doc1", "doc2", "doc3" }, Blurb = "A film crew follows your season, from the pitch to the premiere." });
            Part("doc", 0, new EventDef
            {
                Id = "doc1", Name = "A documentary crew", Go = "Meet the producer",
                Who = (c, ev) => "A streaming documentary crew",
                Blurb = "A film crew wants to follow your season, cameras everywhere. It could make you famous or make you look bad (story, part 1 of 3).",
                WalkName = "Say no", Walk = F(), Cost = F(fans: -1), Fumble = F(fans: -2, trust: -1), FumbleText = "You sign without reading. The producer owns your face now. −2 Fans, sponsor trust −1.",
                Weight = (c, x) => 1.2,
                Rounds =
                {
                    (c, ev) => Q("\"Total access. Hauler, shop, home. Deal?\"",
                        O("terms", "Read the contract closely", "Every page, with a pen.", DSkill.Contract, 12, 0, -1, F(trust: 1, respect: 1), F(), "Your sponsor gets final say on logos.", "You miss the clause about the shower scenes."),
                        O("all", "\"Film everything.\"", "Cameras welcome, day and night.", DSkill.Media, 12, 1, 1, F(fans: 4), F(fans: -1), "The producer can't believe their luck.", "They film you eating cereal for an hour."),
                        O("limits", "Set limits", "\"No cameras in the shop. The crew didn't sign up for this.\"", DSkill.Crew, 11, -1, -1, F(respect: 3), F(respect: -1), "The crew notices you looked out for them.", "The producer goes around you.")),
                },
            });
            Part("doc", 1, new EventDef
            {
                Id = "doc2", Name = "A bad day on camera", Go = "Let them in",
                Who = (c, ev) => "The documentary crew · in the hauler",
                Blurb = "The cameras catch you right after a race. This scene will make the trailer (story, part 2 of 3).",
                WalkName = "Throw them out", Walk = F(fans: -3), Cost = F(fans: -1), Fumble = F(fans: -4, respect: -2), FumbleText = "You kick a camera. Guess which clip is the trailer. −4 Fans, −2 Respect.",
                Sit = (c, ev, o) => { var s = new Situation(); if (ev.Ctx.Dnf && o.Skill == DSkill.Media) s.Dis.Add("DNF: you're in no mood for speeches"); return s; },
                Rounds =
                {
                    (c, ev) => Q(ev.Ctx.Dnf || ev.Ctx.Fin > ev.Ctx.Exp ? "The race went badly and a lens is a foot from your face." : "\"The director wants a real moment. Give us something.\"",
                        O("honest", "Say how it really feels", "No filter.", DSkill.Cool, 12, -1, -1, F(fans: 4, respect: 2), F(fans: -2), "The most honest scene in the film.", "It comes out as whining."),
                        O("crew", "Show them the crew at work", "Turn the camera on the people fixing the car.", DSkill.Crew, 11, -1, -1, F(respect: 3, fans: 2), F(), "The crew become the stars of the episode.", "They film the back of your head."),
                        O("speech", "Give them a speech", "Stand on the toolbox and go.", DSkill.Media, 13, 1, 1, F(fans: 6), F(fans: -2, respect: -1), "That's the trailer, and it's great.", "That's the trailer, and it's not great.")),
                },
            });
            Part("doc", 2, new EventDef
            {
                Id = "doc3", Name = "Premiere night", Go = "Walk the carpet",
                Who = (c, ev) => "The documentary premiere · red carpet",
                Blurb = "The documentary is out. The premiere is full of cameras and the reviews come in tonight (story, part 3 of 3).",
                WalkName = "Skip the premiere", Walk = F(fans: -2), Cost = F(fans: -1), Fumble = F(fans: -4), FumbleText = "You fall asleep in your own documentary, on camera. −4 Fans.",
                Rounds =
                {
                    (c, ev) => Q(Good(c, ev) ? "\"Critics love it. They're calling you the star of the show.\"" : "\"The reviews are mixed, and the producer kept your worst moment in.\"",
                        O("carpet", "Work the red carpet", "Every camera, every question.", DSkill.Media, 13, 1, 1, F(fans: 10, hype: 1), F(fans: -2), "You're everywhere the next morning.", "One bad answer is all anyone quotes."),
                        O("team", "Bring the crew on stage", "\"This film is about them.\"", DSkill.Crew, 11, -1, -1, F(respect: 5, fans: 4, mom: 1), F(respect: -1), "The crew get a standing ovation.", "Half the crew didn't come."),
                        O("qa", "Answer the Q&A straight", "Take every question, even the bad ones.", DSkill.Cool, 12, -1, -1, F(fans: 6, trust: 1), F(fans: -2), "Calm and real. Your sponsor loves it.", "The worst question gets to you.")),
                },
            });

            // ================================================================== save the home track
            stories.Add(new StoryDef { Id = "home", Name = "Save the home track", Parts = new[] { "home1", "home2", "home3" }, Blurb = $"{HomeTrack}, where you learned to race, is closing. Unless you help." });
            Part("home", 0, new EventDef
            {
                Id = "home1", Name = "The home track is closing", Go = "Call the old regulars",
                Who = (c, ev) => HomeTrack + " · where you started",
                Blurb = "The little track where you learned to race has been sold to a developer. The old regulars want your help (story, part 1 of 3).",
                WalkName = "Say you're too busy", Walk = F(fans: -2, respect: -1), Cost = F(money: -500), Fumble = F(fans: -3), FumbleText = "You promise a fundraiser and forget the date. −3 Fans.",
                Weight = (c, x) => c.Series == Series.Stock ? 0.8 : 1.5,
                Rounds =
                {
                    (c, ev) => Q("\"They're turning it into a warehouse unless somebody makes noise.\"",
                        O("post", "Rally your fans online", "Post the old photos. Ask everyone to sign.", DSkill.Fans, 12, 0, 1, F(fans: 4), F(fans: -1), "Ten thousand signatures by morning.", "The post gets buried."),
                        O("chip", "Chip in and ask others to match", "Put in $1,000 and call every driver you know.", DSkill.Pitch, 12, -1, 1, F(money: -1000, respect: 4, fans: 3), F(money: -1000, fans: 1), "The fund doubles overnight.", "Your thousand is most of the fund."),
                        O("regulars", "Organize the old regulars", "A meeting in the grandstand, everybody with a job.", DSkill.Crew, 11, -1, -1, F(respect: 3), F(), "The old guys are fired up.", "Everyone argues about the 1994 finish.")),
                },
            });
            Part("home", 1, new EventDef
            {
                Id = "home2", Name = "County council meeting", Go = "Take the mic",
                Who = (c, ev) => "County council · public comment",
                Blurb = $"The council votes on rezoning {HomeTrack} tonight. You get three minutes at the mic (story, part 2 of 3).",
                WalkName = "Send a letter instead", Walk = F(respect: -1), Cost = F(fans: -1), Fumble = F(fans: -2, respect: -2), FumbleText = "You call the council chair by the wrong name. Twice. −2 Fans, −2 Respect.",
                Rounds =
                {
                    (c, ev) => Q(Good(c, ev) ? "\"The room is packed with your fans. Three minutes. Go.\"" : "\"The room is half empty and the developer's lawyer just spoke.\"",
                        O("history", "Tell the track's history", "Seventy years of Saturday nights.", DSkill.Media, 13, -1, 1, F(fans: 4), F(), "Two council members wipe their eyes.", "You run out of time in 1962."),
                        O("jobs", "Talk jobs and tourism money", "Bring the numbers: hotels, diners, gas stations.", DSkill.Contract, 13, 0, -1, F(respect: 3), F(), "The chair asks for a copy of your numbers.", "The developer's lawyer has better ones."),
                        O("kids", "Bring the kids from the kart league", "Thirty kids in helmets, front row.", DSkill.Fans, 12, -1, 1, F(fans: 5), F(fans: -1), "Nobody can vote against thirty kids in helmets.", "The kids get bored and leave.")),
                },
            });
            Part("home", 2, new EventDef
            {
                Id = "home3", Name = "Dutch Creek's big night", Go = "Drive home",
                Who = (c, ev) => HomeTrack + " · every seat full",
                Blurb = "Every seat is full at Dutch Creek. The whole town is watching you (story, part 3 of 3).",
                WalkName = "Stay away", Walk = F(fans: -3), Cost = F(fans: -1), Fumble = F(fans: -3, respect: -2), FumbleText = "You spin the pace car in front of the whole town. −3 Fans, −2 Respect.",
                Rounds =
                {
                    (c, ev) => Q(Good(c, ev) ? "The council saved the track. It's reopening night and they want you to cut the ribbon." : "The developer gave the track one last season. Tonight could still change his mind.",
                        O("speech", "Give the speech", "What this place gave you.", DSkill.Media, 12, -1, 1, F(fans: 6, respect: 3, hype: 1), F(fans: -1), "The whole town stands up.", "The PA squeals through the best part."),
                        O("laps", "Run hot laps for the crowd", "Your car, their track, flat out.", DSkill.Endure, 12, 1, 1, F(fans: 7, mom: 2), F(fans: -2), "They'll talk about those laps for years.", "You clip the wall in turn 2."),
                        O("kids", "Sign for every kid there", "Until the lights go off.", DSkill.Fans, 11, -1, 1, F(fans: 8), F(fans: -1), "A thousand kids go home with your name.", "The line is too long to finish.")),
                },
            });

            // ================================================================== bad blood (a rival)
            stories.Add(new StoryDef { Id = "feud", Name = "Bad blood", Parts = new[] { "feud1", "feud2", "feud3" }, Blurb = "A rival's grudge, from the parking lot to the banquet.", Who = (c, x) => x.Rival });
            Part("feud", 0, new EventDef
            {
                Id = "feud1", Name = "Words in the parking lot", Go = "Walk over",
                Who = (c, ev) => Foe(c, ev) + " · the drivers' lot",
                Blurb = "Your rival is waiting by your truck after the race. A couple of phones are already out (story, part 1 of 3).",
                WalkName = "Get in the truck and leave", Walk = F(fans: -1), Cost = F(respect: -1), Fumble = F(fans: -2, respect: -3), FumbleText = "Somebody throws a punch. It might have been you. −2 Fans, −3 Respect.",
                Weight = (c, x) => x.Rival == null ? 0 : !x.BeatRival || x.Dmg >= 30 ? 2 : 0.6,
                Rounds =
                {
                    (c, ev) => Q($"{Foe(c, ev)}: \"You and me aren't done.\"",
                        O("cool", "Keep it cool", "\"See you on track.\"", DSkill.Cool, 12, -1, -1, F(respect: 3), F(respect: -1), "You don't take the bait. The garage notices.", "Your voice cracks. The phones catch it."),
                        O("fire", "Give it right back", "\"Then stop crying about it.\"", DSkill.Deflect, 13, 1, 1, F(fans: 5, hype: 1), F(respect: -3, fans: -1), "The clip is everywhere and the fans love it.", "You come off as the bully."),
                        O("talk", "Talk it out, just you two", "Walk away from the phones.", DSkill.Peace, 13, -1, -1, F(respect: 4), F(), "Not friends, but it's a start.", "He records it anyway.")),
                },
            });
            Part("feud", 1, new EventDef
            {
                Id = "feud2", Name = "The drivers' meeting", Go = "Take your seat",
                Who = (c, ev) => "Series officials · drivers' meeting",
                Blurb = "The officials bring up your feud in front of every driver in the series (story, part 2 of 3).",
                WalkName = "Sit in the back and say nothing", Walk = F(respect: -2), Cost = F(respect: -1), Fumble = F(respect: -3, money: -1000), FumbleText = "The officials fine you both, you the most. −3 Respect, −$1,000.",
                Rounds =
                {
                    (c, ev) => Q(Good(c, ev) ? $"\"{Foe(c, ev)} says the feud is over. Is it?\"" : $"\"{Foe(c, ev)} says you're a danger on track. Your answer?\"",
                        O("hand", "Offer a handshake in front of everyone", "Walk across the room.", DSkill.Peace, 12, -1, -1, F(respect: 4), F(respect: -1), "The whole room claps.", "He leaves you hanging."),
                        O("tape", "Quote the tape and the rulebook", "\"Lap 112, look at the tape.\"", DSkill.Contract, 13, 0, -1, F(respect: 3), F(money: -1000), "The officials agree with you.", "The officials fine you for arguing."),
                        O("warn", "Warn him on the record", "\"Next time I won't lift.\"", DSkill.Media, 14, 1, 1, F(fans: 6, mom: 1), F(respect: -3), "Every reporter writes it down.", "Every official writes it down too.", cost: F(money: -500))),
                },
            });
            Part("feud", 2, new EventDef
            {
                Id = "feud3", Name = "Settling it", Go = "Face him",
                Who = (c, ev) => Foe(c, ev) + " · the banquet",
                Blurb = "The feud has been the story all year. Tonight you settle it, one way or another (story, part 3 of 3).",
                WalkName = "Let it fizzle out", Walk = F(), Cost = F(respect: -1), Fumble = F(respect: -2, fans: -2), FumbleText = "It ends in a food fight. The banquet asks you not to come back. −2 Respect, −2 Fans.",
                Rounds =
                {
                    (c, ev) => Q(Good(c, ev) ? $"{Foe(c, ev)} walks over with two drinks." : $"{Foe(c, ev)} is telling everyone you'll never beat him again.",
                        O("bury", "Bury the hatchet", "Take the drink. Shake on it.", DSkill.Peace, 11, -1, -1, F(respect: 6, mom: 1), F(), "The feud ends here. The garage respects you both.", "He shakes, but it isn't over."),
                        O("payback", "Promise payback on track", "\"Next week. Turn 3. You'll see me.\"", DSkill.Media, 13, 1, 1, F(fans: 8, hype: 1, mom: 2), F(fans: -2, respect: -2), "The fans can't wait for next week.", "It sounds like a threat, because it is."),
                        O("joke", "Laugh it off in your speech", "Roast him from the stage.", DSkill.Deflect, 12, 0, 1, F(fans: 6, respect: 2), F(fans: -1), "Even he laughs.", "Nobody laughs. He smirks.")),
                },
            });
        }
    }
}
