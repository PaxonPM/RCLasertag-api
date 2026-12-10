using RCLasertag_api.Models;

namespace test
{
    public class PlayerTests
    {
        [Fact]
        public void WinRate_NoMatches_IsZero()
        {
            var player = new Player();
            Assert.Equal(0, player.WinRate);
        }

        [Fact]
        public void NewPlayer_IsNotAdmin()
        {
            Assert.False(new Player().IsAdmin);
        }

        [Fact]
        public void WinRate_IsCalculatedFromWinsAndLosses()
        {
            var player = new Player { Wins = 3, Losses = 1 };
            Assert.Equal(4, player.MatchesPlayed);
            Assert.Equal(75, player.WinRate);
        }
    
        [Fact]
        public void Score_IsCalculatedFromWinsAndHits()
        {
            var player = new Player { Wins = 10, HitsLanded = 50 };
            Assert.Equal(1100, player.Score);
        }

        [Fact]
        public void NewPlayer_HasADefaultAvatarFromTheAvailableList()
        {
            var player = new Player();
            Assert.Contains(player.Avatar, Player.AvailableAvatars);
        }
    }
}
