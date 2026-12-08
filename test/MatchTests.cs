using RCLasertag_api.Models;

namespace test
{
    public class MatchTests
    {
        private static Match NewMatch() => new() { Player1Username = "frederik", Player2Username = "dustqueen" };

        [Fact]
        public void NewMatch_StartsWaitingWithFullHp()
        {
            var match = NewMatch();

            Assert.Equal(MatchStatus.Waiting, match.Status);
            Assert.Equal(10, match.Player1Hp);
            Assert.Equal(10, match.Player2Hp);
        }

        [Fact]
        public void ApplyGameState_IgnoresRoundAlreadyPlaying()
        {
            var match = NewMatch();

            // Kampen blev oprettet midt i en runde - den skal ikke overtage den
            Assert.False(match.ApplyGameState(3, "PLAYING", 4, 7, null, 10));
            Assert.Equal(MatchStatus.Waiting, match.Status);
            Assert.Null(match.Round);
        }

        [Fact]
        public void ApplyGameState_CountdownBindsRound()
        {
            var match = NewMatch();

            Assert.True(match.ApplyGameState(2, "COUNTDOWN", 10, 10, null, 10));
            Assert.Equal(2, match.Round);
            Assert.Equal(MatchStatus.Countdown, match.Status);
        }

        [Fact]
        public void ApplyGameState_PlayingUpdatesHp()
        {
            var match = NewMatch();
            match.ApplyGameState(1, "COUNTDOWN", 10, 10, null, 10);

            Assert.True(match.ApplyGameState(1, "PLAYING", 8, 5, null, 10));

            Assert.Equal(MatchStatus.Playing, match.Status);
            Assert.Equal(8, match.Player1Hp);
            Assert.Equal(5, match.Player2Hp);
        }

        [Fact]
        public void ApplyGameState_OtherRound_IsIgnored()
        {
            var match = NewMatch();
            match.ApplyGameState(1, "COUNTDOWN", 10, 10, null, 10);

            Assert.False(match.ApplyGameState(2, "PLAYING", 1, 1, null, 10));
            Assert.Equal(10, match.Player1Hp);
        }

        [Fact]
        public void ApplyGameState_Result_FinishesWithWinner()
        {
            var match = NewMatch();
            match.ApplyGameState(1, "COUNTDOWN", 10, 10, null, 10);

            match.ApplyGameState(1, "RESULT", 3, 0, 1, 10);

            Assert.Equal(MatchStatus.Finished, match.Status);
            Assert.Equal("frederik", match.WinnerUsername);
            Assert.False(match.IsActive);
        }

        [Fact]
        public void ApplyGameState_FinishedMatch_IsNotChanged()
        {
            var match = NewMatch();
            match.ApplyGameState(1, "COUNTDOWN", 10, 10, null, 10);
            match.ApplyGameState(1, "RESULT", 0, 2, 2, 10);

            Assert.False(match.ApplyGameState(1, "PLAYING", 10, 10, null, 10));
            Assert.Equal(0, match.Player1Hp);
        }

        [Fact]
        public void ApplyGameState_ClampsHp()
        {
            var match = NewMatch();
            match.ApplyGameState(1, "COUNTDOWN", 99, -3, null, 10);

            Assert.Equal(10, match.Player1Hp);
            Assert.Equal(0, match.Player2Hp);
        }
    }
}
