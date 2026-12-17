using System;
using System.Collections.Generic;
using System.Linq;
using GreenFlag.Sim;
using GreenFlag.View;
using Xunit;

namespace GreenFlag.Sim.Tests
{
    /// <summary>Board Q170: 30+ off-track events, stories told over several races, and a random schedule.</summary>
    public class StoryTests
    {
        static Race Quick(RaceSetup s)
        {
            s.PitPolicy = PitPolicy.Bot;
            var r = new Race(s);
            double next = 4;
            for (int i = 0; i < 200000 && !r.Done; i++)
            {
                r.Tick();
                if (r.T >= next && r.Attempt == null && r.Hand.Count > 0)
                {
                    next = r.T + 4;
                    foreach (var h in r.Hand.ToList()) if (r.PlayCard(h.Uid) == null) break;
                }
            }
            Assert.True(r.Done);
            return r;
        }

        static Career Ready(uint seed = 3)
        {
            var c = Career.New("drafter", seed: seed);
            c.EnterGarage();
            Assert.True(c.SignSponsor(c.SponsorOffers[0].Id));
            return c;
        }

        static CheckCtx Ctx() => new CheckCtx { Fin = 14, Start = 13, Exp = 12, Dmg = 45, Track = "Talon Ridge Superspeedway", TrackId = "ridge", Rival = "Cole Mercer" };

        static void Answer(Career c)
        {
            for (int g = 0; g < 6 && !c.Event.Done; g++)
            {
                var o = c.EventRound().Opts.First(x => !x.Auto);
                Assert.Null(c.EventChoose(o.Id));
                Assert.True(c.EventNext());
            }
        }

        [Fact]
        public void Every_series_has_plenty_to_draw_from_and_every_story_is_whole()
        {
            foreach (var s in new[] { Series.Kart, Series.Late, Series.Stock })
                Assert.True(OffTrack.All.Count(e => e.Only == null || e.Only.Contains(s)) >= 28, $"{s}");
            Assert.Equal(4, OffTrack.Stories.Count);
            foreach (var S in OffTrack.Stories)
            {
                Assert.Equal(3, S.Parts.Length);
                for (int i = 0; i < S.Parts.Length; i++)
                {
                    var E = OffTrack.Get(S.Parts[i]);
                    Assert.Equal(S.Id, E.Story);
                    Assert.Equal(i, E.Part);
                    // only the opener is drawn; the later parts come when the story calls them
                    if (i == 0) Assert.NotNull(E.Weight); else Assert.Null(E.Weight);
                }
            }
        }

        [Fact]
        public void Story_openers_come_once_a_career_and_never_while_another_story_runs()
        {
            var c = Ready();
            var x = Ctx();
            var openers = OffTrack.Stories.Select(S => S.Parts[0]).ToList();
            var free = Enumerable.Range(0, 600).Select(i => OffTrack.Pick(c, x, new List<string>(), new SimRng((uint)i + 1))).ToList();
            Assert.Contains(free, openers.Contains);
            Assert.DoesNotContain(free, id => OffTrack.Get(id).Story != null && OffTrack.Get(id).Part > 0);
            var had = Enumerable.Range(0, 600).Select(i => OffTrack.Pick(c, x, new List<string>(), new SimRng((uint)i + 1), new List<string> { "doc", "home" })).ToList();
            Assert.DoesNotContain("doc1", had);
            Assert.DoesNotContain("home1", had);
            var busy = Enumerable.Range(0, 600).Select(i => OffTrack.Pick(c, x, new List<string>(), new SimRng((uint)i + 1), new List<string>(), openers: false)).ToList();
            Assert.DoesNotContain(busy, id => OffTrack.Get(id).Story != null);
        }

        [Fact]
        public void Events_you_have_had_come_up_less()
        {
            var c = Ready();
            var x = Ctx();
            int Count(IDictionary<string, int> seen) => Enumerable.Range(0, 2000).Count(i => OffTrack.Pick(c, x, new List<string>(), new SimRng((uint)i + 1), seen: seen) == "merch");
            int fresh = Count(null), had = Count(new Dictionary<string, int> { ["merch"] = 3 });
            Assert.True(had * 2 < fresh, $"merch {fresh} times fresh, {had} after having it 3 times");
        }

        [Fact]
        public void A_part_schedules_the_next_two_or_three_races_on_and_walking_ends_the_story()
        {
            var c = Ready();
            var st = new StoryState { Id = "doc", Due = c.Results.Count };
            c.Stories.Add(st);
            c.Event = new OffTrackEvent { Id = "doc1", Season = c.Season, Ctx = Ctx(), Ceil = 1200 };
            Assert.Same(st, c.StoryOf(c.Event));
            Answer(c);
            Assert.Equal(1, st.Part);
            Assert.Single(st.Scores);
            Assert.InRange(st.Due - c.Results.Count, 2, 3);
            Assert.False(st.Done);
            // part 2: the score so far is on every check
            st.Scores[0] = 2;
            c.Event = new OffTrackEvent { Id = "doc2", Season = c.Season, Ctx = Ctx(), Ceil = 1200 };
            var b = c.CheckFor(c.EventRound().Opts[0]);
            Assert.Contains(b.L, l => l.V == 1 && l.Src.StartsWith("The documentary: it's gone your way", StringComparison.Ordinal));
            st.Scores[0] = -1;
            b = c.CheckFor(c.EventRound().Opts[0]);
            Assert.Contains(b.L, l => l.V == -1 && l.Src.StartsWith("The documentary: it's gone badly", StringComparison.Ordinal));
            Assert.True(c.EventWalk());
            Assert.True(st.Done);
            Assert.True(st.Walked);
            Assert.Equal(1, st.Part);
        }

        [Fact]
        public void The_last_part_finishes_the_story_and_the_question_follows_how_it_went()
        {
            var c = Ready();
            var st = new StoryState { Id = "home", Part = 2, Scores = new List<int> { 1, 1 } };
            c.Stories.Add(st);
            c.Event = new OffTrackEvent { Id = "home3", Season = c.Season, Ctx = Ctx(), Ceil = 1200 };
            Assert.StartsWith("The council saved the track", c.EventRound().Q, StringComparison.Ordinal);
            st.Scores = new List<int> { -1, -2 };
            Assert.StartsWith("The developer gave the track one last season", c.EventRound().Q, StringComparison.Ordinal);
            Answer(c);
            Assert.True(st.Done);
            Assert.False(st.Walked);
            Assert.Equal(3, st.Part);
            Assert.Equal(3, st.Scores.Count);
        }

        /// <summary>A long career through the menus: the schedule moves around, many different events come up, and stories
        /// open, wait for their gaps, and finish across races (and seasons).</summary>
        [Fact]
        public void A_career_sees_many_events_and_tells_its_stories_over_several_races()
        {
            var m = new CareerMenu { PickPersona = "drafter", NewSeed = 33 };
            var bot = new MenuBot();
            var seen = new List<(int race, int season, int after, string id)>();
            int done = 0;
            for (int i = 0; i < 400000 && done < 40; i++)
            {
                if (m.RaceWanted != null) { m.RaceFinished(Quick(m.TakeRace())); done++; continue; }
                var ev = m.Career?.Event;
                if (ev != null && (seen.Count == 0 || seen[seen.Count - 1].season != ev.Season || seen[seen.Count - 1].after != ev.After)) seen.Add((m.Career.Results.Count, ev.Season, ev.After, ev.Id));
                Assert.True(bot.Step(m));
            }
            var c = m.Career;
            Assert.True(seen.Select(s => s.id).Distinct().Count() >= 15, $"only {seen.Select(s => s.id).Distinct().Count()} different events: {string.Join(", ", seen.Select(s => s.id))}");
            // the schedule differs from season to season
            var bySeason = seen.GroupBy(s => s.season).Select(g => string.Join(",", g.Select(s => s.after))).ToList();
            Assert.True(bySeason.Distinct().Count() >= 2, string.Join(" | ", bySeason));
            Assert.Contains(c.Stories, st => st.Done && !st.Walked);
            foreach (var st in c.Stories)
            {
                var S = OffTrack.StoryById(st.Id);
                var at = S.Parts.Take(st.Done ? S.Parts.Length : st.Part).Select(pid => seen.First(s => s.id == pid).race).ToList();
                for (int k = 1; k < at.Count; k++) Assert.True(at[k] - at[k - 1] >= S.GapLo, $"{S.Name}: parts after races {string.Join(", ", at)}");
            }
            Assert.True(c.Stories.Count(s => !s.Done) <= 1);
        }

        [Fact]
        public void Stories_survive_a_save_and_a_version_11_save_starts_with_none()
        {
            var c = Ready();
            c.Stories.Add(new StoryState { Id = "feud", Who = "Cole Mercer", Part = 1, Due = 7, Season = 1, Scores = new List<int> { -1 } });
            c.Stories.Add(new StoryState { Id = "doc", Part = 3, Done = true, Season = 1, Scores = new List<int> { 1, 0, 2 } });
            c.EventsSeen["press"] = 3; c.EventsSeen["merch"] = 1;
            var text = CareerSave.Write(new SaveGame { Career = c, SavedAt = new DateTime(2026, 12, 17, 12, 0, 0, DateTimeKind.Utc) });
            var back = CareerSave.Read(text).Career;
            Assert.Equal(2, back.Stories.Count);
            Assert.Equal("Cole Mercer", back.Stories[0].Who);
            Assert.Equal(new[] { -1 }, back.Stories[0].Scores);
            Assert.Equal(7, back.Stories[0].Due);
            Assert.True(back.Stories[1].Done);
            Assert.Equal(3, back.Stories[1].Score);
            Assert.Equal(3, back.EventsSeen["press"]);
            Assert.Equal(1, back.EventsSeen["merch"]);
            var j = JsonValue.Obj().Set("eventsHeld", JsonValue.Of(new[] { "press", "dinner", "press" }));
            Career.MigrateV11(j);
            Assert.Empty(j["stories"].Items);
            Assert.Equal(2, j["eventsSeen"]["press"].Int());
            Assert.Equal(1, j["eventsSeen"]["dinner"].Int());
        }
    }
}
